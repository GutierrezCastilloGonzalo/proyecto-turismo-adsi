namespace Auth.Application.Dtos;

public sealed record CreateRolePermissionDto(string Resource, string Action);

public sealed record CreateRoleRequest(
    string Name,
    string? Description,
    IReadOnlyList<CreateRolePermissionDto>? Permissions = null
);

public sealed record UpdateRolePermissionDto(string Resource, string Action);

public sealed record UpdateRoleRequest(
    string Name,
    string? Description,
    IReadOnlyList<UpdateRolePermissionDto>? Permissions = null
);
