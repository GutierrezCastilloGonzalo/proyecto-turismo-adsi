using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.Bookings.Itineraries.Dtos;

public static class BookingItineraryResponseMapper
{
    /// <summary>
    /// <paramref name="paxBasis"/> = pax de la línea para calcular el reparto; null deja
    /// PerPaxShare sin calcular (la plantilla no tiene pax). La conversión a la moneda
    /// principal viaja aparte (fase-2): <paramref name="convertedAmount"/> con su
    /// <paramref name="convertedCurrencyCode"/>.
    /// </summary>
    public static BookingItineraryCostResponse ToResponse(
        this BookingItineraryCost entity,
        string? serviceName,
        int? paxBasis = null,
        decimal? convertedAmount = null,
        string? convertedCurrencyCode = null
    ) =>
        new(
            entity.Id,
            entity.BookingItineraryId,
            entity.ServiceId,
            serviceName,
            entity.SupplierId,
            entity.Supplier?.Person?.DisplayName,
            entity.BillingUnit,
            entity.Quantity,
            entity.UnitPrice,
            entity.LineTotal,
            paxBasis.HasValue ? entity.PerPaxShare(paxBasis.Value) : null,
            paxBasis,
            entity.CurrencyId,
            entity.Currency?.Code,
            entity.SourceItineraryCostId,
            convertedAmount,
            convertedCurrencyCode
        );

    public static BookingItineraryResponse ToResponse(
        this BookingItinerary entity,
        string? tourName,
        IReadOnlyList<BookingItineraryCostResponse> costs,
        IReadOnlyList<MissingTranslation>? missingTranslations = null
    ) =>
        new(
            entity.Id,
            entity.BookingId,
            entity.BookingItemId,
            tourName,
            entity.DayNumber,
            entity.Title,
            entity.Description,
            entity.SourceItineraryId,
            entity.IsEdited,
            costs,
            missingTranslations ?? [],
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
