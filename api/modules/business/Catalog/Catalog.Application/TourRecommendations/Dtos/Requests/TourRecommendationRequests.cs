namespace Catalog.Application.TourRecommendations.Dtos;

public sealed record SetTourRecommendationsRequest(IReadOnlyList<Guid> RecommendationIds);
