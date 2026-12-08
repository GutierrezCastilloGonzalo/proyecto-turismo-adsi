using Catalog.Domain.Entities;

namespace Catalog.Application.Tours.Dtos;

public static class TourResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static TourResponse ToResponse(this Tour entity) =>
        new(
            entity.Id,
            null,
            null,
            entity.Days,
            entity.Nights,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );

    public static TourResponse WithText(
        this TourResponse response,
        string? name,
        string? description
    ) => response with { Name = name, Description = description };
}
