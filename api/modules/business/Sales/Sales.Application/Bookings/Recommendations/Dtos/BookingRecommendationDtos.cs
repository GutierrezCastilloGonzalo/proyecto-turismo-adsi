namespace Sales.Application.Bookings.Recommendations.Dtos;

public sealed record BookingRecommendationResponse(
    Guid Id,
    Guid BookingId,
    Guid? BookingItemId,
    Guid? RecommendationId,
    string RecommendationText,
    int SortOrder,
    bool IsEdited,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public sealed record CreateBookingRecommendationRequest(
    string RecommendationText,
    Guid? RecommendationId = null,
    Guid? BookingItemId = null
);

public sealed record UpdateBookingRecommendationRequest(string RecommendationText);

public sealed record ReorderBookingRecommendationsRequest(IReadOnlyList<Guid> OrderedIds);
