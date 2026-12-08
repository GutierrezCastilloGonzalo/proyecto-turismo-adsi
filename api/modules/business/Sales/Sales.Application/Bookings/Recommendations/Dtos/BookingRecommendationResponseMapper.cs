using Sales.Domain.Entities;

namespace Sales.Application.Bookings.Recommendations.Dtos;

public static class BookingRecommendationResponseMapper
{
    public static BookingRecommendationResponse ToResponse(this BookingRecommendation r) =>
        new(
            r.Id,
            r.BookingId,
            r.BookingItemId,
            r.RecommendationId,
            r.RecommendationText,
            r.SortOrder,
            r.IsEdited,
            r.CreatedAt,
            r.UpdatedAt
        );
}
