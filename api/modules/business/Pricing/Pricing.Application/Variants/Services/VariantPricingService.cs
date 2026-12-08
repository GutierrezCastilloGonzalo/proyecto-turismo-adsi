using Catalog.Domain.Repositories;
using Pricing.Application.Shared.Services;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Pricing.Application.Variants.Services;

/// <summary>
/// Precio por pasajero de una combinación, en la moneda del tarifario del tour.
/// <c>TourVariantId</c> es null cuando la combinación todavía no se materializó como variante.
/// </summary>
public sealed record VariantPriceResult(
    Guid? TourVariantId,
    decimal PricePerPax,
    Guid CurrencyId,
    string CurrencyCode,
    bool FromTier,
    decimal GroupProratePerPax = 0
);

public interface IVariantPricingService
{
    Task<VariantPriceResult> CalculateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        int paxCount,
        CancellationToken ct = default
    ) => CalculateAsync(tourId, tourAttributeValueIds, paxCount, null, ct);

    Task<VariantPriceResult> CalculateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        int paxCount,
        int? groupPaxCount,
        CancellationToken ct = default
    );
}

/// <summary>
/// Resuelve el precio <b>por pasajero</b> de una combinación:
/// <code>
/// precio_pax = tramo que cubra ese pax, si la variante ya existe y lo tiene configurado
///            = si no, tarifario.BasePrice + Σ PriceExtra de los valores elegidos
///              (+ costos por grupo ÷ pax del tour, si BasePriceSource == Calculated)
/// </code>
/// </summary>
public sealed class VariantPricingService(
    ITourTariffRepository tariffs,
    ICurrencyRepository currencies,
    ITourVariantCombinationResolver combinations,
    ITourVariantRepository variants,
    IVariantPriceTierRepository tiers,
    IItineraryRepository? itineraries = null,
    IItineraryCostRepository? itineraryCosts = null,
    ICurrencyConversionService? currencyConversion = null
) : IVariantPricingService
{
    public Task<VariantPriceResult> CalculateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        int paxCount,
        CancellationToken ct = default
    ) => CalculateAsync(tourId, tourAttributeValueIds, paxCount, null, ct);

    public async Task<VariantPriceResult> CalculateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        int paxCount,
        int? groupPaxCount,
        CancellationToken ct = default
    )
    {
        DomainException.ThrowIf(paxCount <= 0, "El número de pasajeros debe ser mayor a 0.");

        var tariff =
            await tariffs.GetByTourIdAsync(tourId, ct)
            ?? throw new NotFoundException($"El tour '{tourId}' no tiene tarifario configurado.");

        var currency =
            await currencies.FindByIdAsync(tariff.CurrencyId, ct)
            ?? throw new NotFoundException(
                $"Moneda con Id '{tariff.CurrencyId}' no encontrada en el catálogo."
            );

        var chosen = await combinations.ResolveAsync(tourId, tourAttributeValueIds, ct);

        var signature = TourVariant.BuildSignature([.. chosen.Select(x => x.Value.Id)]);
        var variant = await variants.FindBySignatureAsync(tourId, signature, ct);

        if (variant is not null)
        {
            var tier = await tiers.FindCoveringAsync(variant.Id, paxCount, ct);
            if (tier is not null)
            {
                return new VariantPriceResult(
                    variant.Id,
                    tier.PricePerPax,
                    tariff.CurrencyId,
                    currency.Code,
                    FromTier: true
                );
            }
        }

        var groupProratePerPax = 0m;
        if (tariff.BasePriceSource == TourTariff.BasePriceSources.Calculated)
        {
            var divisor = groupPaxCount is > 0 ? groupPaxCount.Value : paxCount;
            var groupTotal = await ComputeGroupTotalAsync(
                tourId,
                tariff.CurrencyId,
                currency.Code,
                ct
            );
            if (groupTotal > 0m)
                groupProratePerPax = decimal.Round(groupTotal / divisor, 2);
        }

        var computed = tariff.BasePrice + chosen.Sum(x => x.Value.PriceExtra) + groupProratePerPax;
        DomainException.ThrowIf(
            computed < 0,
            "Los descuentos de la combinación dejan el precio por pasajero en negativo."
        );

        return new VariantPriceResult(
            variant?.Id,
            decimal.Round(computed, 2),
            tariff.CurrencyId,
            currency.Code,
            FromTier: false,
            GroupProratePerPax: groupProratePerPax
        );
    }

    private async Task<decimal> ComputeGroupTotalAsync(
        Guid tourId,
        Guid targetCurrencyId,
        string targetCurrencyCode,
        CancellationToken ct
    )
    {
        if (itineraries is null || itineraryCosts is null || currencyConversion is null)
            return 0m;

        var days = await itineraries.FindByTourAsync(tourId, ct);
        if (days.Count == 0)
            return 0m;

        var costs = await itineraryCosts.ListByItineraryIdsAsync([.. days.Select(d => d.Id)], ct);
        var groupCosts = costs
            .Where(c =>
                c.BillingUnit != ItineraryCost.BillingUnits.PerPerson
                && c.BillingUnit != ItineraryCost.BillingUnits.Free
                && c.UnitPrice.HasValue
                && c.CurrencyId.HasValue
            )
            .ToList();
        if (groupCosts.Count == 0)
            return 0m;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        decimal total = 0m;
        foreach (var cost in groupCosts)
        {
            if (cost.CurrencyId == targetCurrencyId)
            {
                total += cost.LineTotal;
                continue;
            }

            try
            {
                var converted = await currencyConversion.ConvertAsync(
                    cost.LineTotal,
                    cost.CurrencyId!.Value,
                    targetCurrencyId,
                    today,
                    sourceCurrencyCode: cost.Currency?.Code,
                    targetCurrencyCode: targetCurrencyCode,
                    ct: ct
                );
                total += converted.ConvertedAmount;
            }
            catch (ConflictException)
            {
                // Si falta tasa para un costo grupal, no bloquea la cotización;
                // la alerta de tasa faltante se muestra en la reserva.
            }
        }

        return total;
    }
}
