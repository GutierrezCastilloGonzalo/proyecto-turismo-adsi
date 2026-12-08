using Suppliers.Domain.Entities;

namespace Suppliers.Application.SupplierCategories.Dtos;

public static class SupplierCategoryResponseMapper
{
    public static SupplierCategoryResponse ToResponse(this SupplierCategory entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.ColorHex,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt
        );
}
