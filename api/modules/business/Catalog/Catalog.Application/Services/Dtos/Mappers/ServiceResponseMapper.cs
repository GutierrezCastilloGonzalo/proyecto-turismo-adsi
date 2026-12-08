using Catalog.Domain.Entities;

namespace Catalog.Application.Services.Dtos;

public static class ServiceResponseMapper
{
    /// <summary>Mapea lo estructural. El texto se compone aparte: la entidad no lo tiene.</summary>
    public static ServiceResponse ToResponse(this Service entity) =>
        new(
            entity.Id,
            null,
            entity.ServiceType,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );

    public static ServiceResponse WithText(this ServiceResponse response, string? name) =>
        response with
        {
            Name = name,
        };
}
