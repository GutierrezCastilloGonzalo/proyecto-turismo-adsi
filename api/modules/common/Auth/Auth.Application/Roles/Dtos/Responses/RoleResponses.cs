namespace Auth.Application.Dtos;

public record RolePermissionDto(
    string Resource,
    string Action,
    string Key,
    string? ResourceDisplayName = null,
    string? ResourceDescription = null,
    string? ActionDisplayName = null,
    string? ActionDescription = null
);

public record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt = null,
    DateTimeOffset? DeletedAt = null,
    Guid? CreatedBy = null,
    IReadOnlyCollection<RolePermissionDto>? Permissions = null
);

public sealed record CreateRoleResponse(Guid Id);

public sealed record MessageResponse(string Message);
