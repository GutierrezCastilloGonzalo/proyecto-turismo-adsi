using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Shared.Services;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Common;

namespace Sales.Application.Bookings.Pricing;

/// <summary>
/// Explica de dónde sale el precio de una línea: base tarifaria + extras por pax + ajuste de tramo
/// + parte operativa del paquete por pax. Todo en la moneda del paquete usando la tasa congelada
/// de la línea (no la de hoy). Informativo: nunca reescribe el precio.
/// </summary>
public sealed class BookingPriceExplainer(
    IUnitOfWork uow,
    ITourTariffRepository tariffs,
    IVariantPriceTierRepository tiers,
    IBookingItemRepository bookingItems,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    ICurrencyConversionService currencyConversion
)
{
    public async Task<PriceBreakdown> ExplainAsync(
        BookingItem item,
        string mainCurrency,
        CancellationToken ct,
        IReadOnlyCollection<Guid>? excludedCostIds = null
    )
    {
        var rate = item.ExchangeRateUsed ?? 1m;
        var components = new List<PriceComponent>();

        if (item.IsTourLine)
        {
            var tariff = await tariffs.GetByTourIdAsync(item.TourId, ct);
            var basePerPax = Math.Round((tariff?.BasePrice ?? 0m) * rate, 2);
            components.Add(new PriceComponent("Base tarifaria", basePerPax));

            var extras = await uow.Query<TourVariantValue>()
                .AsNoTracking()
                .Where(x => x.TourVariantId == item.TourVariantId)
                .Select(x => new
                {
                    Code = x.TourAttributeValue.VariantAttributeValue.Code,
                    x.TourAttributeValue.PriceExtra,
                })
                .ToListAsync(ct);
            var extrasTotal = 0m;
            foreach (var extra in extras.Where(e => e.PriceExtra != 0m))
            {
                var converted = Math.Round(extra.PriceExtra * rate, 2);
                extrasTotal += converted;
                components.Add(new PriceComponent($"Extra {extra.Code} por pax", converted));
            }

            var tierAdjustment = Math.Round(item.UnitAmount - basePerPax - extrasTotal, 2);
            if (tierAdjustment != 0m)
            {
                var hasTier =
                    item.TourVariantId is { } tvId
                    && await tiers.FindCoveringAsync(tvId, item.Quantity, ct) is not null;
                if (hasTier)
                {
                    components.Add(new PriceComponent("Tramo por volumen", tierAdjustment));
                }
                else
                {
                    var tourLines = (await bookingItems.ListByBookingIdAsync(item.BookingId, ct))
                        .Where(x => x.IsTourLine && x.TourId == item.TourId)
                        .ToList();
                    var totalTourPax =
                        tourLines.Count > 0 ? tourLines.Sum(x => x.Quantity) : item.Quantity;
                    components.Add(
                        new PriceComponent(
                            $"Prorrateo por grupo (÷ {totalTourPax} pax)",
                            tierAdjustment
                        )
                    );
                }
            }
        }
        var (share, unconverted) = await PackageShareAsync(item, mainCurrency, excludedCostIds, ct);
        if (share != 0m || unconverted == 0)
            components.Add(new PriceComponent("Costos operativos por pax (estimado)", share));
        if (unconverted > 0)
            components.Add(
                new PriceComponent($"Costos en otra moneda sin convertir ({unconverted})", 0m)
            );
        else
        {
            var diff = Math.Round(item.UnitAmount - share, 2);
            components.Add(new PriceComponent("Diferencia bruta por pax (venta - costos)", diff));
        }

        return new PriceBreakdown(components, item.UnitAmount, mainCurrency);
    }

    private async Task<(decimal Share, int Unconverted)> PackageShareAsync(
        BookingItem item,
        string mainCurrency,
        IReadOnlyCollection<Guid>? excludedCostIds,
        CancellationToken ct
    )
    {
        var bookingLines = await bookingItems.ListByBookingIdAsync(item.BookingId, ct);
        var tourLines = bookingLines.Where(x => x.IsTourLine && x.TourId == item.TourId).ToList();
        var tourItemIds = tourLines.Count > 0 ? tourLines.Select(x => x.Id).ToHashSet() : [item.Id];
        var totalTourPax = tourLines.Count > 0 ? tourLines.Sum(x => x.Quantity) : item.Quantity;

        var allDays = await days.ListByBookingAsync(item.BookingId, ct);
        var itemDays = allDays
            .Where(d => d.BookingItemId.HasValue && tourItemIds.Contains(d.BookingItemId.Value))
            .ToList();
        if (itemDays.Count == 0)
            return (0m, 0);

        var costs = await dayCosts.ListByItineraryIdsAsync(itemDays.Select(x => x.Id).ToList(), ct);
        if (excludedCostIds?.Count > 0)
            costs = costs.Where(x => !excludedCostIds.Contains(x.Id)).ToList();
        var currencyIds = costs
            .Where(x => x.CurrencyId.HasValue && x.UnitPrice.HasValue)
            .Select(x => x.CurrencyId!.Value)
            .Distinct()
            .ToList();
        var codes = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => currencyIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var mainCurrencyId = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => x.Code == mainCurrency)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(ct);

        var share = 0m;
        var unconverted = 0;
        foreach (var cost in costs.Where(x => x.UnitPrice.HasValue))
        {
            if (cost.CurrencyId is not { } currencyId)
            {
                unconverted++;
                continue;
            }

            var perPax = cost.PerPaxShare(totalTourPax);
            if (perPax == 0m)
                continue;

            var code = codes.GetValueOrDefault(currencyId);
            if (string.Equals(code, mainCurrency, StringComparison.OrdinalIgnoreCase))
            {
                share += perPax;
                continue;
            }

            if (mainCurrencyId is not null && code is not null)
            {
                try
                {
                    var converted = await currencyConversion.ConvertAsync(
                        perPax,
                        currencyId,
                        mainCurrencyId.Value,
                        item.RateDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
                        sourceCurrencyCode: code,
                        targetCurrencyCode: mainCurrency,
                        ct: ct
                    );
                    share += converted.ConvertedAmount;
                    continue;
                }
                catch
                {
                    unconverted++;
                }
            }
            else
            {
                unconverted++;
            }
        }

        return (Math.Round(share, 2), unconverted);
    }
}
