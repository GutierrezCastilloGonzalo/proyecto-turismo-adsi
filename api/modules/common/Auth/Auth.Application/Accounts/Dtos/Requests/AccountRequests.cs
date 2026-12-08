namespace Auth.Application.Dtos;

public sealed record CreatePanelUserRequest(
    string Email,
    string Password,
    IReadOnlyList<Guid> RoleIds,
    string FirstName,
    string DocumentType,
    string DocumentNumber,
    string? FirstLastName = null,
    string? SecondLastName = null
);

public sealed record CompleteProfileRequest(
    string FirstName,
    string DocumentType,
    string DocumentNumber,
    string? FirstLastName = null,
    string? SecondLastName = null
);

public sealed record ChangeAccountEmailRequest(string Email);

public sealed record SetAccountPasswordRequest(string Password);

public sealed record SetUserRolesRequest(
    IReadOnlyList<Guid> RoleIds,
    IReadOnlyList<Guid>? GrantedBranchIds = null
);
