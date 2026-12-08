using Auth.Domain.Entities;

namespace Auth.Application.Dtos;

public static class RoleResponseMapper
{
    public static RoleDto ToResponse(this AppRole entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.DeletedAt,
            entity.CreatedBy,
            entity.Permissions.Select(p => p.ToResponse()).ToList()
        );

    public static RolePermissionDto ToResponse(this RolePermission permission) =>
        new(permission.Resource, permission.Action, permission.Key);
}
