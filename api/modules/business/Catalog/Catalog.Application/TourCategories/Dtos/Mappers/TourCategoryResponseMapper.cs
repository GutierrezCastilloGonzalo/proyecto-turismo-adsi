using Catalog.Domain.Entities;

namespace Catalog.Application.TourCategories.Dtos;

public static class TourCategoryResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static TourCategoryResponse ToResponse(this TourCategory entity) =>
        new(entity.Id, null, entity.IsActive, entity.CreatedAt, entity.UpdatedAt, entity.DeletedAt);

    public static TourCategoryResponse WithText(this TourCategoryResponse response, string? name) =>
        response with
        {
            Name = name,
        };
}
