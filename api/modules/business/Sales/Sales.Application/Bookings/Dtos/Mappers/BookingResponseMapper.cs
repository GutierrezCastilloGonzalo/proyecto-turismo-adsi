using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.Bookings.Dtos;

public static class BookingResponseMapper
{
    public static BookingResponse ToResponse(
        this Booking entity,
        IReadOnlyList<BookingItemResponse> items,
        string? customerName,
        string? sellerName,
        string languageName,
        IReadOnlyList<BookingWarning>? warnings = null
    ) =>
        new(
            entity.Id,
            entity.Code,
            entity.Name,
            entity.NameIsCustom,
            entity.CustomerId,
            customerName,
            entity.SellerId,
            sellerName,
            entity.LanguageId,
            languageName,
            entity.TravelDate,
            entity.MainCurrency,
            entity.PaxCount,
            entity.Status,
            entity.TotalAmount,
            items,
            warnings ?? [],
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );
}
