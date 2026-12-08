using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.BookingItems.Dtos;

public static class BookingItemResponseMapper
{
    public static BookingItemResponse ToResponse(
        this BookingItem entity,
        IReadOnlyList<string>? optionalValues = null,
        PriceBreakdown? priceBreakdown = null,
        IReadOnlyList<MissingTranslation>? missingTranslations = null,
        IReadOnlyList<BookingWarning>? warnings = null
    )
    {
        return new(
            entity.Id,
            entity.BookingId,
            entity.TourId,
            entity.TourName,
            entity.TourVariantId,
            entity.VariantLabel,
            entity.Quantity,
            entity.OriginalAmount,
            entity.OriginalCurrency,
            entity.UnitAmount,
            entity.Subtotal,
            entity.ExchangeRateUsed,
            entity.RateDate,
            entity.SortOrder,
            optionalValues ?? [],
            entity.CreatedAt,
            entity.IsCustomized,
            entity.CustomizationNotes,
            priceBreakdown,
            missingTranslations ?? [],
            warnings ?? []
        );
    }
}
