using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Shared.Services;
using Pricing.Application.Variants.Services;
using Pricing.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems;

/// <summary>
/// Mantiene sincronizado el prorrateo por grupo de las líneas hermanas de un mismo tour
/// cuando se agrega o quita una variante del paquete.
/// </summary>
internal static class BookingTourPricingSync
{
    public static async Task<LinePrice> ConvertLinePriceAsync(
        Booking booking,
        Guid originalCurrencyId,
        decimal amount,
        ICurrencyRepository currencies,
        ICurrencyConversionService currencyConversion,
        CancellationToken ct
    )
    {
        var originalCurrency = await currencies.FindByIdAsync(originalCurrencyId, ct);
        if (originalCurrency is null)
            throw new NotFoundException(
                $"Moneda con Id '{originalCurrencyId}' no encontrada en el catálogo."
            );

        var mainCurrency = await currencies.GetByCodeAsync(booking.MainCurrency, ct);
        if (mainCurrency is null)
            throw new NotFoundException(
                $"Moneda '{booking.MainCurrency}' no encontrada en el catálogo."
            );

        var conversion = await currencyConversion.ConvertAsync(
            amount,
            originalCurrency.Id,
            mainCurrency.Id,
            DateOnly.FromDateTime(DateTime.UtcNow),
            originalCurrency.Code,
            booking.MainCurrency,
            ct
        );

        return new LinePrice(
            amount,
            originalCurrency.Code,
            conversion.ConvertedAmount,
            conversion.ExchangeRateUsed,
            conversion.RateDate
        );
    }

    public static async Task SyncSiblingPricesAsync(
        Booking booking,
        IReadOnlyList<BookingItem> siblingsOfTour,
        int totalTourPax,
        IUnitOfWork uow,
        IVariantPricingService pricing,
        ICurrencyRepository currencies,
        ICurrencyConversionService currencyConversion,
        CancellationToken ct
    )
    {
        if (siblingsOfTour.Count == 0 || totalTourPax <= 0)
            return;

        foreach (var sibling in siblingsOfTour)
        {
            if (sibling.TourVariantId is not { } variantId)
                continue;

            var valueIds = await uow.Query<TourVariantValue>()
                .AsNoTracking()
                .Where(x => x.TourVariantId == variantId)
                .Select(x => x.TourAttributeValueId)
                .ToListAsync(ct);

            var recalculated = await pricing.CalculateAsync(
                sibling.TourId,
                valueIds,
                sibling.Quantity,
                totalTourPax,
                ct
            );

            if (recalculated.FromTier)
                continue;

            var linePrice = await ConvertLinePriceAsync(
                booking,
                recalculated.CurrencyId,
                recalculated.PricePerPax,
                currencies,
                currencyConversion,
                ct
            );
            sibling.UpdatePrice(linePrice);
        }
    }
}
