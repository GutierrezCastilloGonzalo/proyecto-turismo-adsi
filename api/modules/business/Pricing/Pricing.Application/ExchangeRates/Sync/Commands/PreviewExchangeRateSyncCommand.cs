using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;
using Setup.Domain.Sync;

namespace Pricing.Application.ExchangeRates.Sync.Commands;

public sealed record PreviewExchangeRateSyncCommand(
    string BaseCurrencyCode = "USD",
    string TargetCurrencyCode = "PEN",
    DateOnly? From = null,
    DateOnly? To = null
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed class PreviewExchangeRateSyncCommandValidator
    : AbstractValidator<PreviewExchangeRateSyncCommand>
{
    public PreviewExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.BaseCurrencyCode).NotEmpty();
        RuleFor(x => x.TargetCurrencyCode).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.From is null || x.To is null || x.From <= x.To)
            .WithMessage("La fecha 'desde' no puede ser posterior a 'hasta'.");
    }
}

public sealed class PreviewExchangeRateSyncCommandHandler(
    IUnitOfWork uow,
    IValidator<PreviewExchangeRateSyncCommand> validator,
    ICurrencyRepository currencies,
    IExchangeRateRepository exchangeRates,
    IExchangeRateSyncRunRepository runs,
    IEnumerable<IExchangeRateSource> sources,
    IDistributedSyncLock syncLock,
    ICurrentUserContext currentUser,
    ILogger<PreviewExchangeRateSyncCommandHandler> logger
) : CommandHandler<PreviewExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>(uow, validator)
{
    private const int DefaultLookbackDays = 7;

    protected override async Task<ExchangeRateSyncPreviewResponse> Execute(
        PreviewExchangeRateSyncCommand request,
        CancellationToken ct
    )
    {
        var baseCurrency =
            await currencies.GetByCodeAsync(request.BaseCurrencyCode, ct)
            ?? throw new NotFoundException(
                $"No existe la moneda {request.BaseCurrencyCode} en el catálogo."
            );
        var targetCurrency =
            await currencies.GetByCodeAsync(request.TargetCurrencyCode, ct)
            ?? throw new NotFoundException(
                $"No existe la moneda {request.TargetCurrencyCode} en el catálogo."
            );

        var candidates = sources
            .Where(s => s.Supports(request.BaseCurrencyCode, request.TargetCurrencyCode))
            .ToList();
        if (candidates.Count == 0)
            throw new ConflictException(
                $"Ningún proveedor de tipo de cambio cubre {request.BaseCurrencyCode}/"
                    + $"{request.TargetCurrencyCode}. Cargalo manualmente."
            );

        var lockName = ExchangeRateSyncLockKeys.For(
            request.BaseCurrencyCode,
            request.TargetCurrencyCode
        );
        if (!await syncLock.TryAcquireAsync(lockName, ct))
            throw new ConflictException(
                "Ya hay una sincronización de tipo de cambio en curso para este par, esperá a que termine."
            );

        var (from, to) = await ResolveDateRangeAsync(
            request,
            baseCurrency.Id,
            targetCurrency.Id,
            ct
        );

        var (source, fetch) = await FetchFromFirstAvailableSourceAsync(
            candidates,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode,
            baseCurrency.Id,
            targetCurrency.Id,
            from,
            to,
            ct
        );

        var run = ExchangeRateSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Preview,
            source.Name,
            baseCurrency.Id,
            targetCurrency.Id,
            from,
            to,
            currentUser.AccountId
        );
        runs.Add(run);

        try
        {
            run.SetSourceUrl(fetch.SourceUrl);

            var diff = await ExchangeRateSyncDiffCalculator.ComputeAsync(
                fetch.Quotes,
                baseCurrency.Id,
                targetCurrency.Id,
                exchangeRates,
                ct
            );

            if (diff is { Created: 0, Updated: 0 })
                run.CompleteAsNoData(diff.Fingerprint, diff.Unchanged);
            else
                run.CompleteAsPreview(diff.Fingerprint, diff.Created, diff.Updated, diff.Unchanged);

            return new ExchangeRateSyncPreviewResponse(
                from,
                to,
                diff.Created,
                diff.Updated,
                diff.Unchanged,
                diff.Fingerprint,
                [
                    .. fetch.Quotes.Select(q => new ExchangeRateSyncQuoteResponse(
                        q.RateDate,
                        q.BuyRate,
                        q.SellRate
                    )),
                ]
            );
        }
        catch (Exception ex) when (ex is not ConflictException)
        {
            run.Fail(ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Recorre las fuentes que cubren el par y usa la primera que responde. Una fuente caída
    /// (cualquier error salvo rango no soportado) sólo se registra y se prueba la siguiente;
    /// el rango no soportado mantiene el 409 actual y si ninguna responde se propaga el último error.
    /// </summary>
    private async Task<(
        IExchangeRateSource Source,
        ExchangeRateFetchResult Fetch
    )> FetchFromFirstAvailableSourceAsync(
        List<IExchangeRateSource> candidates,
        string baseCurrencyCode,
        string targetCurrencyCode,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        Exception? lastError = null;

        foreach (var candidate in candidates)
        {
            try
            {
                var fetch = await candidate.FetchAsync(
                    baseCurrencyCode,
                    targetCurrencyCode,
                    from,
                    to,
                    ct
                );
                return (candidate, fetch);
            }
            catch (ExchangeRateSourceRangeNotSupportedException ex)
            {
                var rangeRun = ExchangeRateSyncRun.Start(
                    SyncRunTrigger.Manual,
                    SyncRunMode.Preview,
                    candidate.Name,
                    baseCurrencyId,
                    targetCurrencyId,
                    from,
                    to,
                    currentUser.AccountId
                );
                runs.Add(rangeRun);
                rangeRun.Fail(ex.Message);
                throw new ConflictException(ex.Message);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "La fuente de tipo de cambio {SourceName} falló para {Base}/{Target}; se prueba la siguiente.",
                    candidate.Name,
                    baseCurrencyCode,
                    targetCurrencyCode
                );
                lastError = ex;
            }
        }

        var failedRun = ExchangeRateSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Preview,
            candidates[0].Name,
            baseCurrencyId,
            targetCurrencyId,
            from,
            to,
            currentUser.AccountId
        );
        runs.Add(failedRun);
        failedRun.Fail(lastError?.Message ?? "Ninguna fuente de tipo de cambio respondió.");
        // Que ninguna fuente traiga el par es un resultado esperado (monedas raras, fuente caída),
        // no un error del servidor: 409 con el motivo, para que el admin ofrezca cargarlo a mano.
        var reason = lastError is null ? "" : $" {lastError.Message}";
        throw new ConflictException(
            $"Ninguna fuente pudo traer el tipo de cambio {baseCurrencyCode}/{targetCurrencyCode}."
                + $"{reason} Cárgalo manualmente."
        );
    }

    private async Task<(DateOnly From, DateOnly To)> ResolveDateRangeAsync(
        PreviewExchangeRateSyncCommand request,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        CancellationToken ct
    )
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var to = request.To ?? today;

        if (request.From is { } explicitFrom)
            return (explicitFrom, to);

        var lastApplied = await runs.GetLatestAppliedAsync(baseCurrencyId, targetCurrencyId, ct);
        var from = lastApplied is not null
            ? lastApplied.ToDate.AddDays(1)
            : today.AddDays(-DefaultLookbackDays);

        return (from > to ? to : from, to);
    }
}
