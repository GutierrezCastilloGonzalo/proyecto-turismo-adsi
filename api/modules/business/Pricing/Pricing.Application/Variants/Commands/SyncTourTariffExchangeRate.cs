using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Sync.Commands;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Sincronización acotada desde el tarifario: quien edita el tarifario puede traer la tasa de
/// hoy de un par que el tour necesita para calcular su precio base (una moneda de sus costos →
/// la moneda elegida), sin el permiso general de sincronizar tipos de cambio.
/// </summary>
public static class TourTariffSyncPair
{
    public static void EnsureNeeded(
        IReadOnlyCollection<string> costCurrencyCodes,
        string baseCurrencyCode,
        string targetCurrencyCode
    )
    {
        if (string.Equals(baseCurrencyCode, targetCurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException("La moneda de origen y la de destino deben ser distintas.");

        if (!costCurrencyCodes.Contains(baseCurrencyCode, StringComparer.OrdinalIgnoreCase))
            throw new ConflictException(
                $"El tour no tiene costos en {baseCurrencyCode.ToUpperInvariant()}: no necesita ese tipo de cambio."
            );
    }

    /// <summary>Monedas de los costos con monto (FREE no se convierte).</summary>
    public static async Task<IReadOnlyCollection<string>> CostCurrencyCodesAsync(
        Guid tourId,
        IItineraryRepository itineraries,
        IItineraryCostRepository itineraryCosts,
        CancellationToken ct
    )
    {
        var days = await itineraries.FindByTourAsync(tourId, ct);
        if (days.Count == 0)
            return [];
        var costs = await itineraryCosts.ListByItineraryIdsAsync([.. days.Select(d => d.Id)], ct);
        return costs
            .Where(c => c.BillingUnit != ItineraryCost.BillingUnits.Free)
            .Select(c => c.Currency?.Code)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);
}

public sealed record PreviewTourTariffExchangeRateSyncCommand(
    Guid TourId,
    string BaseCurrencyCode,
    string TargetCurrencyCode
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed record ApplyTourTariffExchangeRateSyncCommand(
    Guid TourId,
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    DateOnly Date,
    string ExpectedFingerprint
) : IRequest<ExchangeRateSyncPreviewResponse>;

public sealed class PreviewTourTariffExchangeRateSyncCommandValidator
    : AbstractValidator<PreviewTourTariffExchangeRateSyncCommand>
{
    public PreviewTourTariffExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TargetCurrencyCode).NotEmpty().Length(3);
    }
}

public sealed class ApplyTourTariffExchangeRateSyncCommandValidator
    : AbstractValidator<ApplyTourTariffExchangeRateSyncCommand>
{
    public ApplyTourTariffExchangeRateSyncCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TargetCurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.ExpectedFingerprint).NotEmpty();
    }
}

public sealed class PreviewTourTariffExchangeRateSyncCommandHandler(
    IItineraryRepository itineraries,
    IItineraryCostRepository itineraryCosts,
    ISender sender,
    IValidator<PreviewTourTariffExchangeRateSyncCommand> validator
) : IRequestHandler<PreviewTourTariffExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>
{
    public async Task<ExchangeRateSyncPreviewResponse> Handle(
        PreviewTourTariffExchangeRateSyncCommand request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var codes = await TourTariffSyncPair.CostCurrencyCodesAsync(
            request.TourId,
            itineraries,
            itineraryCosts,
            ct
        );
        TourTariffSyncPair.EnsureNeeded(
            codes,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode
        );

        var today = TourTariffSyncPair.Today();
        return await sender.Send(
            new PreviewExchangeRateSyncCommand(
                request.BaseCurrencyCode.ToUpperInvariant(),
                request.TargetCurrencyCode.ToUpperInvariant(),
                today,
                today
            ),
            ct
        );
    }
}

public sealed class ApplyTourTariffExchangeRateSyncCommandHandler(
    IItineraryRepository itineraries,
    IItineraryCostRepository itineraryCosts,
    ISender sender,
    IValidator<ApplyTourTariffExchangeRateSyncCommand> validator
) : IRequestHandler<ApplyTourTariffExchangeRateSyncCommand, ExchangeRateSyncPreviewResponse>
{
    public async Task<ExchangeRateSyncPreviewResponse> Handle(
        ApplyTourTariffExchangeRateSyncCommand request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var codes = await TourTariffSyncPair.CostCurrencyCodesAsync(
            request.TourId,
            itineraries,
            itineraryCosts,
            ct
        );
        TourTariffSyncPair.EnsureNeeded(
            codes,
            request.BaseCurrencyCode,
            request.TargetCurrencyCode
        );

        // Un solo día: el mismo que devolvió el preview (hoy). El fingerprint protege del resto.
        return await sender.Send(
            new ApplyExchangeRateSyncCommand(
                request.Date,
                request.Date,
                request.ExpectedFingerprint,
                request.BaseCurrencyCode.ToUpperInvariant(),
                request.TargetCurrencyCode.ToUpperInvariant()
            ),
            ct
        );
    }
}
