namespace Auth.Domain.Authorization;

/// <summary>
/// Catálogo de módulos de permisos exportado a <c>wwwroot/static-data.ts</c> (docs/Auth).
/// </summary>
public sealed class PermissionModulesCatalog
{
    public required IReadOnlyList<PermissionModuleDescriptor> Modules { get; init; } = [];
}

public sealed class PermissionModuleDescriptor
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public required int Order { get; init; }
    public string? IconKey { get; init; }
    public string? RouteKey { get; init; }
    public required IReadOnlyList<string> Resources { get; init; } = [];
}
