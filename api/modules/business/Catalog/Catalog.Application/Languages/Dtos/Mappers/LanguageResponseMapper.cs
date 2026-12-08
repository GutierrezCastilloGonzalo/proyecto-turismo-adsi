using Catalog.Domain.Entities;

namespace Catalog.Application.Languages.Dtos;

public static class LanguageResponseMapper
{
    public static LanguageResponse ToResponse(this Language entity) =>
        new(
            entity.Id,
            entity.Code,
            entity.Name,
            entity.IsDefault,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
}
