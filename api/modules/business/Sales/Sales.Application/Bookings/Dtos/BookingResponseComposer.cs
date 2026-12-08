using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Bookings.Dtos;

/// <summary>
/// Arma un BookingResponse completo con sus líneas. Compartido entre Create/Update/Confirm/
/// Cancel/GetById para no repetir la composición. El nombre del tour ya viene congelado en cada
/// línea, así que no hay nada que resolver contra i18n.
/// </summary>
public static class BookingResponseComposer
{
    public static async Task<BookingResponse> ComposeAsync(
        Booking entity,
        string? customerName,
        string? sellerName,
        string languageName,
        IBookingItemRepository bookingItems,
        CancellationToken ct,
        IReadOnlyList<BookingWarning>? warnings = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<MissingTranslation>>? missingByItem = null,
        Bookings.Pricing.BookingPriceExplainer? explainer = null
    )
    {
        var items = await bookingItems.ListByBookingIdAsync(entity.Id, ct);
        var itemResponses = new List<BookingItemResponse>(items.Count);
        foreach (var i in items)
        {
            PriceBreakdown? breakdown = null;
            if (explainer is not null)
            {
                try
                {
                    breakdown = await explainer.ExplainAsync(i, entity.MainCurrency, ct);
                }
                catch
                {
                    // Informativo: no bloquea la composición si falla
                }
            }
            itemResponses.Add(
                i.ToResponse(
                    missingTranslations: missingByItem?.GetValueOrDefault(i.Id) ?? [],
                    priceBreakdown: breakdown
                )
            );
        }

        return entity.ToResponse(itemResponses, customerName, sellerName, languageName, warnings);
    }
}
