using Catalog.Application.Services.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using MediatR;
using Pricing.Application.Shared.Services;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Queries;

public sealed record GetBookingItinerariesQuery(Guid BookingId)
    : IRequest<IReadOnlyList<BookingItineraryResponse>>;

/// <summary>Los días del paquete con sus costos, ya con nombres de servicio y proveedor.</summary>
public sealed class GetBookingItinerariesQueryHandler(
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    ILanguageRepository languages,
    ICurrencyRepository currencies,
    ICurrencyConversionService currencyConversion,
    SaleTextFreezer freezer,
    ISender sender
) : IRequestHandler<GetBookingItinerariesQuery, IReadOnlyList<BookingItineraryResponse>>
{
    public async Task<IReadOnlyList<BookingItineraryResponse>> Handle(
        GetBookingItinerariesQuery request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var list = await days.ListByBookingAsync(booking.Id, ct);
        if (list.Count == 0)
            return [];

        var costs = await dayCosts.ListByItineraryIdsAsync([.. list.Select(x => x.Id)], ct);
        var serviceNames = await ServiceTranslationComposer.LoadAsync(
            sender,
            [.. costs.Select(x => x.ServiceId).Distinct()],
            ct
        );
        var items = await bookingItems.ListByBookingIdAsync(booking.Id, ct);
        var tourNameByItem = items.ToDictionary(x => x.Id, x => x.TourName);
        var paxByTour = items
            .Where(x => x.IsTourLine)
            .GroupBy(x => x.TourId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var paxByItem = items.ToDictionary(
            x => x.Id,
            x => x.IsTourLine ? paxByTour.GetValueOrDefault(x.TourId, x.Quantity) : x.Quantity
        );
        var itemByDay = list.Where(x => x.BookingItemId.HasValue)
            .ToDictionary(x => x.Id, x => x.BookingItemId!.Value);
        var missingByDay = await MissingByDayAsync(booking.LanguageId, list, ct);

        // Monto convertido a la moneda de la cotización con la tasa de la tabla a la
        // fecha del snapshot de cada línea (o la más reciente si no hay).
        var mainCurrency = await currencies.GetByCodeAsync(booking.MainCurrency, ct);
        var rateDateByItem = items.ToDictionary(
            x => x.Id,
            x => x.RateDate ?? DateOnly.FromDateTime(DateTime.UtcNow)
        );
        var convertedByCost = await ConvertedAmountsAsync(
            costs,
            list,
            booking.MainCurrency,
            mainCurrency?.Id,
            rateDateByItem,
            ct
        );

        var costsByDay = costs
            .GroupBy(x => x.BookingItineraryId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<BookingItineraryCostResponse>)
                        g.Select(c =>
                                c.ToResponse(
                                    serviceNames.GetValueOrDefault(c.ServiceId),
                                    itemByDay.TryGetValue(c.BookingItineraryId, out var itemId)
                                        ? paxByItem.GetValueOrDefault(itemId)
                                        : null,
                                    convertedByCost.GetValueOrDefault(c.Id),
                                    convertedByCost.ContainsKey(c.Id) ? booking.MainCurrency : null
                                )
                            )
                            .ToList()
            );

        return list.Select(d =>
                d.ToResponse(
                    d.BookingItemId is { } itemId ? tourNameByItem.GetValueOrDefault(itemId) : null,
                    costsByDay.GetValueOrDefault(d.Id) ?? [],
                    missingByDay.GetValueOrDefault(d.Id)
                )
            )
            .ToList();
    }

    /// <summary>
    /// Convierte cada costo con monto a la moneda principal usando la tabla de tipos de
    /// cambio a la fecha del snapshot de su línea. Sin moneda o sin tasa: sin conversión.
    /// </summary>
    private async Task<Dictionary<Guid, decimal>> ConvertedAmountsAsync(
        IReadOnlyList<Sales.Domain.Entities.BookingItineraryCost> costs,
        IReadOnlyList<Sales.Domain.Entities.BookingItinerary> days,
        string mainCurrencyCode,
        Guid? mainCurrencyId,
        Dictionary<Guid, DateOnly> rateDateByItem,
        CancellationToken ct
    )
    {
        var result = new Dictionary<Guid, decimal>();
        if (mainCurrencyId is null)
            return result;

        var itemByDay = days.ToDictionary(x => x.Id, x => x.BookingItemId);
        foreach (var cost in costs)
        {
            // Se convierte el total de línea (lo pagado al proveedor), no el precio unitario.
            // FREE no tiene precio: sin conversión.
            if (cost.UnitPrice is null || cost.CurrencyId is not { } currencyId)
                continue;
            var amount = cost.LineTotal;
            if (
                string.Equals(
                    cost.Currency?.Code,
                    mainCurrencyCode,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                result[cost.Id] = amount;
                continue;
            }

            var asOf =
                itemByDay.GetValueOrDefault(cost.BookingItineraryId) is { } itemId
                && rateDateByItem.TryGetValue(itemId, out var rateDate)
                    ? rateDate
                    : DateOnly.FromDateTime(DateTime.UtcNow);
            try
            {
                var converted = await currencyConversion.ConvertAsync(
                    amount,
                    currencyId,
                    mainCurrencyId.Value,
                    asOf,
                    sourceCurrencyCode: cost.Currency?.Code,
                    targetCurrencyCode: mainCurrencyCode,
                    ct: ct
                );
                result[cost.Id] = converted.ConvertedAmount;
            }
            catch (ConflictException)
            {
                // Sin tasa disponible: se muestra solo el monto original.
            }
        }

        return result;
    }

    /// <summary>
    /// Qué textos de la plantilla siguen sin traducción en el idioma de la venta, por día.
    /// Sólo lectura para banners: no cambia el snapshot congelado.
    /// </summary>
    private async Task<Dictionary<Guid, IReadOnlyList<MissingTranslation>>> MissingByDayAsync(
        Guid languageId,
        IReadOnlyList<Sales.Domain.Entities.BookingItinerary> list,
        CancellationToken ct
    )
    {
        var result = new Dictionary<Guid, IReadOnlyList<MissingTranslation>>();
        var sourced = list.Where(x => x.SourceItineraryId.HasValue).ToList();
        if (sourced.Count == 0)
            return result;

        var language = await languages.FindByIdAsync(languageId, ct);
        var locale = language?.Code ?? string.Empty;
        var sourceIds = sourced.Select(x => x.SourceItineraryId!.Value).Distinct().ToList();
        var titles = await freezer.FreezeAsync(
            CatalogEntityTypes.Itinerary,
            sourceIds,
            "title",
            locale,
            ct
        );
        var descriptions = await freezer.FreezeAsync(
            CatalogEntityTypes.Itinerary,
            sourceIds,
            "description",
            locale,
            ct
        );

        foreach (var day in sourced)
        {
            var sourceId = day.SourceItineraryId!.Value;
            var missing = titles
                .Missing.Where(x => x.EntityId == sourceId)
                .Concat(descriptions.Missing.Where(x => x.EntityId == sourceId))
                .ToList();
            if (missing.Count > 0)
                result[day.Id] = missing;
        }

        return result;
    }
}
