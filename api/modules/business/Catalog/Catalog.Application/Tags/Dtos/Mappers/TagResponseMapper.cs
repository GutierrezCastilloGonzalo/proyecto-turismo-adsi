using Catalog.Domain.Entities;

namespace Catalog.Application.Tags.Dtos;

public static class TagResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static TagResponse ToResponse(this Tag entity) =>
        new(entity.Id, null, entity.IsActive, entity.CreatedAt, entity.UpdatedAt, entity.DeletedAt);

    public static TagResponse WithText(this TagResponse response, string? name) =>
        response with
        {
            Name = name,
        };
}
