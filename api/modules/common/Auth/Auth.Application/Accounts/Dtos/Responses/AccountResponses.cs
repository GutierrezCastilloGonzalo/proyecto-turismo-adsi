namespace Auth.Application.Dtos;

public sealed record AccountResponse(
    Guid Id,
    string Email,
    Guid? PersonId,
    string? DisplayName,
    bool IsActive,
    bool MustChangePassword,
    DateTimeOffset CreatedAt
);

public sealed record NaturalPersonProfileDto(
    Guid Id,
    string FirstName,
    string? FirstLastName,
    string? SecondLastName,
    string DocumentType,
    string DocumentNumber,
    string DisplayName
);

public sealed record AccountProfileResponse(
    Guid Id,
    string Email,
    bool MustChangePassword,
    bool IsSystemSeed,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    Guid? PersonId,
    NaturalPersonProfileDto? Person
);

public sealed record LoginResponse(
    Guid? SessionId,
    Guid AccountId,
    string Email,
    DateTimeOffset ExpiresAt,
    string? AccessToken = null,
    string? RefreshToken = null,
    DateTimeOffset? AccessTokenExpiresAt = null,
    string? CsrfToken = null
);

public sealed record SessionListItem(
    Guid Id,
    string IpAddress,
    string? UserAgent,
    bool IsPersistent,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsCurrent
);

public sealed record PanelUserListItemDto(
    Guid Id,
    string Email,
    Guid? PersonId,
    string? DisplayName,
    bool IsActive,
    bool IsSystemSeed,
    bool MustChangePassword,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles
);

public sealed record AccountRolesResponse(
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<Guid> GrantedBranchIds
);
