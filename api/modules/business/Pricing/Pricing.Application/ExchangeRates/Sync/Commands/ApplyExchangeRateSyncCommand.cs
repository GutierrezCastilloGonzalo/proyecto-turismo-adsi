using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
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

public sealed record ApplyExchangeRateSyncCommand(
    DateOnly From,
    DateOnly To,
    string ExpectedFingerprint,
    string BaseCurrencyCode = "USD",
    string TargetCurrencyCode = "PEN"
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed class ApplyExchangeRateSyncCommandValidator
    : AbstractValidator<ApplyExchangeRateSyncCommand>
{
    public ApplyExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.ExpectedFingerprint).NotEmpty();
        RuleFor(x => x.BaseCurrencyCode).NotEmpty();
        RuleFor(x => x.TargetCurrencyCode).NotEmpty();
        RuleFor(x => x).Must(x => x.From <= x.To).WithMessage("Rango de fechas inválido.");
    }
}

public sealed class ApplyExchangeRateSyncCommandHandler(
    IUnitOfWork uow,
    IValidator<ApplyExchangeRateSyncCommand> validator,
    ICurrencyRepository currencies,
    IExchangeRateRepository exchangeRates,
    IExchangeRateSyncRunRepository runs,
    IEnumerable<IExchangeRateSource> sources,
    IDistributedSyncLock syncLock,
    ICurrentUserContext currentUser,
    ILogger<ApplyExchangeRateSyncCommandHandler> logger
) : CommandHandler<ApplyExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>(uow, validator)
{
    protected override async Task<ExchangeRateSyncPreviewResponse> Execute(
        ApplyExchangeRateSyncCommand request,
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

        // Un par, una dirección (igual que al crear): si el inverso ya tiene registros en el
        // rango, se bloquea antes de traer nada para no aplicar a medias.
        var inverseExists = await uow.Query<ExchangeRate>()
            .AnyAsync(
                x =>
                    x.IsActive
                    && x.RateDate >= request.From
                    && x.RateDate <= request.To
                    && x.BaseCurrencyId == targetCurrency.Id
                    && x.TargetCurrencyId == baseCurrency.Id,
                ct
            );
        if (inverseExists)
            throw new ConflictException(
                $"Ya existe el par inverso {request.TargetCurrencyCode}/{request.BaseCurrencyCode} en ese rango: sincroniza esa dirección en vez de duplicar."
            );

        var (source, fetch) = await FetchFromFirstAvailableSourceAsync(
            candidates,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode,
            baseCurrency.Id,
            targetCurrency.Id,
            request.From,
            request.To,
            ct
        );

        var run = ExchangeRateSyncRun.Start(
            SyncRunTrigger.Manual,
            SyncRunMode.Apply,
            source.Name,
            baseCurrency.Id,
            targetCurrency.Id,
            request.From,
            request.To,
            currentUser.AccountId
        );
        runs.Add(run);

        try
        {
            run.SetSourceUrl(fetch.SourceUrl);

            var freshFingerprint = ExchangeRateSyncDiffCalculator.ComputeFingerprint(fetch.Quotes);
            if (
                !string.Equals(
                    freshFingerprint,
                    request.ExpectedFingerprint,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new ConflictException(
                    "El tipo de cambio de la fuente cambió desde el último preview, volvé a previsualizar."
                );
            }

            var created = 0;
            var updated = 0;
            var unchanged = 0;

            foreach (var quote in fetch.Quotes)
            {
                var existing = await exchangeRates.GetByDateAndPairAsync(
                    quote.RateDate,
                    baseCurrency.Id,
                    targetCurrency.Id,
                    ct
                );

                if (existing is null)
                {
                    exchangeRates.Add(
                        new ExchangeRate(
                            quote.RateDate,
                            baseCurrency.Id,
                            targetCurrency.Id,
                            quote.BuyRate,
                            quote.SellRate
                        )
                    );
                    created++;
                    continue;
                }

                if (existing.BuyRate != quote.BuyRate || existing.SellRate != quote.SellRate)
                {
                    existing.Update(quote.BuyRate, quote.SellRate);
                    updated++;
                }
                else
                {
                    unchanged++;
                }
            }

            if (created == 0 && updated == 0)
                run.CompleteAsNoData(freshFingerprint, unchanged);
            else
                run.CompleteAsApplied(freshFingerprint, created, updated, unchanged);

            return new ExchangeRateSyncPreviewResponse(
                request.From,
                request.To,
                created,
                updated,
                unchanged,
                freshFingerprint,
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
                    SyncRunMode.Apply,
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
            SyncRunMode.Apply,
            candidates[0].Name,
            baseCurrencyId,
            targetCurrencyId,
            from,
            to,
            currentUser.AccountId
        );
        runs.Add(failedRun);
        failedRun.Fail(lastError?.Message ?? "Ninguna fuente de tipo de cambio respondió.");
        // Igual que en el preview: que ninguna fuente traiga el par es un 409 con motivo, no un 500.
        var reason = lastError is null ? "" : $" {lastError.Message}";
        throw new ConflictException(
            $"Ninguna fuente pudo traer el tipo de cambio {baseCurrencyCode}/{targetCurrencyCode}."
                + $"{reason} Cárgalo manualmente."
        );
    }
}
