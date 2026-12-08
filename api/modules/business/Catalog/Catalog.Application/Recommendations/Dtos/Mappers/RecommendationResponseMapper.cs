using Catalog.Domain.Entities;

namespace Catalog.Application.Recommendations.Dtos;

public static class RecommendationResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static RecommendationResponse ToResponse(this Recommendation entity) =>
        new(entity.Id, null, entity.IsActive, entity.CreatedAt, entity.UpdatedAt, entity.DeletedAt);

    public static RecommendationResponse WithText(
        this RecommendationResponse response,
        string? name
    ) => response with { Name = name };
}
