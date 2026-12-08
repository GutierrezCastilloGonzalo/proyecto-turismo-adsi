using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Shared.Services;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries;

/// <summary>
/// Sincroniza los costos operativos de los días del paquete con el precio de venta de su línea (<see cref="BookingItem"/>).
/// Cuando el asesor añade, modifica o quita un costo en la cotización, la diferencia se refleja en la venta al cliente.
/// </summary>
public sealed class BookingItemCostSynchronizer(
    IUnitOfWork uow,
    IBookingItemRepository bookingItems,
    ICurrencyConversionService currencyConversion
)
{
    public async Task<decimal> CostShareInMainCurrencyAsync(
        BookingItineraryCost cost,
        BookingItem item,
        string mainCurrency,
        CancellationToken ct
    )
    {
        if (
            cost.UnitPrice is null
            || cost.CurrencyId is null
            || cost.BillingUnit == BookingItineraryCost.BillingUnits.Free
        )
            return 0m;

        var perPax = cost.PerPaxShare(item.Quantity);
        if (perPax <= 0m)
            return 0m;

        var costCurrency = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => x.Id == cost.CurrencyId.Value)
            .Select(x => new { x.Id, x.Code })
            .SingleOrDefaultAsync(ct);

        if (costCurrency is null)
            return Math.Round(perPax, 2);

        if (string.Equals(costCurrency.Code, mainCurrency, StringComparison.OrdinalIgnoreCase))
            return Math.Round(perPax, 2);

        var mainCurrencyId = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => x.Code == mainCurrency)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(ct);

        if (mainCurrencyId is null)
            return Math.Round(perPax, 2);

        try
        {
            var converted = await currencyConversion.ConvertAsync(
                perPax,
                cost.CurrencyId.Value,
                mainCurrencyId.Value,
                item.RateDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
                sourceCurrencyCode: costCurrency.Code,
                targetCurrencyCode: mainCurrency,
                ct: ct
            );
            return Math.Round(converted.ConvertedAmount, 2);
        }
        catch (ConflictException)
        {
            return Math.Round(perPax, 2);
        }
    }

    public async Task AdjustForCreatedCostAsync(
        Booking booking,
        BookingItinerary day,
        BookingItineraryCost cost,
        CancellationToken ct
    )
    {
        if (!day.BookingItemId.HasValue)
            return;
        var item = await bookingItems.FindByIdAsync(day.BookingItemId.Value, ct);
        if (item is null)
            return;

        var share = await CostShareInMainCurrencyAsync(cost, item, booking.MainCurrency, ct);
        if (share <= 0m)
            return;

        var prevSubtotal = item.Subtotal;
        item.ApplyPriceAdjustment(
            share,
            $"costo agregado en itinerario: +{share:0.00} {booking.MainCurrency}"
        );
        booking.RecalculateTotal(booking.TotalAmount - prevSubtotal + item.Subtotal);
    }

    public async Task AdjustForUpdatedCostAsync(
        Booking booking,
        BookingItinerary day,
        decimal oldShare,
        BookingItineraryCost newCost,
        CancellationToken ct
    )
    {
        if (!day.BookingItemId.HasValue)
            return;
        var item = await bookingItems.FindByIdAsync(day.BookingItemId.Value, ct);
        if (item is null)
            return;

        var newShare = await CostShareInMainCurrencyAsync(newCost, item, booking.MainCurrency, ct);
        var delta = Math.Round(newShare - oldShare, 2);
        if (delta == 0m)
            return;

        var prevSubtotal = item.Subtotal;
        var sign = delta > 0 ? "+" : "";
        item.ApplyPriceAdjustment(
            delta,
            $"costo editado en itinerario: {sign}{delta:0.00} {booking.MainCurrency}"
        );
        booking.RecalculateTotal(booking.TotalAmount - prevSubtotal + item.Subtotal);
    }

    public async Task AdjustForDeletedCostAsync(
        Booking booking,
        BookingItinerary day,
        BookingItineraryCost cost,
        CancellationToken ct
    )
    {
        if (!day.BookingItemId.HasValue)
            return;
        var item = await bookingItems.FindByIdAsync(day.BookingItemId.Value, ct);
        if (item is null)
            return;

        var share = await CostShareInMainCurrencyAsync(cost, item, booking.MainCurrency, ct);
        if (share <= 0m)
            return;

        var prevSubtotal = item.Subtotal;
        item.ApplyPriceAdjustment(
            -share,
            $"costo eliminado en itinerario: -{share:0.00} {booking.MainCurrency}"
        );
        booking.RecalculateTotal(booking.TotalAmount - prevSubtotal + item.Subtotal);
    }

    public async Task AdjustForDeletedDayAsync(
        Booking booking,
        BookingItinerary day,
        IReadOnlyList<BookingItineraryCost> dayCosts,
        CancellationToken ct
    )
    {
        if (!day.BookingItemId.HasValue || dayCosts.Count == 0)
            return;
        var item = await bookingItems.FindByIdAsync(day.BookingItemId.Value, ct);
        if (item is null)
            return;

        var totalShare = 0m;
        foreach (var cost in dayCosts)
        {
            totalShare += await CostShareInMainCurrencyAsync(cost, item, booking.MainCurrency, ct);
        }

        totalShare = Math.Round(totalShare, 2);
        if (totalShare <= 0m)
            return;

        var prevSubtotal = item.Subtotal;
        item.ApplyPriceAdjustment(
            -totalShare,
            $"día {day.DayNumber} eliminado de itinerario: -{totalShare:0.00} {booking.MainCurrency}"
        );
        booking.RecalculateTotal(booking.TotalAmount - prevSubtotal + item.Subtotal);
    }
}
