using Catalog.Domain.Entities;

namespace Catalog.Application.Destinations.Dtos;

public static class DestinationResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static DestinationResponse ToResponse(this Destination entity) =>
        new(entity.Id, null, entity.IsActive, entity.CreatedAt, entity.UpdatedAt, entity.DeletedAt);

    public static DestinationResponse WithText(this DestinationResponse response, string? name) =>
        response with
        {
            Name = name,
        };
}
