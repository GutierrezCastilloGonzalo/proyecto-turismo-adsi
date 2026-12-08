using Sales.Domain.Entities;

namespace Sales.Application.Bookings.Services.Dtos;

public static class BookingServiceResponseMapper
{
    public static BookingServiceResponse ToResponse(this BookingService s) =>
        new(
            s.Id,
            s.BookingId,
            s.BookingItemId,
            s.ServiceId,
            s.ServiceName,
            s.IsIncluded,
            s.Notes,
            s.SortOrder,
            s.IsEdited,
            s.CreatedAt,
            s.UpdatedAt
        );
}
