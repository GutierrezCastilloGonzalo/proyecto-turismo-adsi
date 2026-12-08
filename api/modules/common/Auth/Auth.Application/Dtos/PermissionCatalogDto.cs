namespace Auth.Application.Dtos;

public sealed record ActionDefinitionDto(string Action, string? DisplayName, string? Description);

public sealed record ResourceDefinitionDto(
    string Resource,
    string? DisplayName,
    string? Description,
    IReadOnlyList<ActionDefinitionDto> Actions
);

public sealed record PermissionModuleDescriptorDto(
    string Id,
    string Label,
    string? Description,
    int Order,
    string? IconKey,
    string? RouteKey,
    IReadOnlyList<string> Resources
);

public sealed record PermissionModulesCatalogDto(
    IReadOnlyList<PermissionModuleDescriptorDto> Modules
);
