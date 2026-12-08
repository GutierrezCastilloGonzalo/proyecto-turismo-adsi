namespace Auth.Domain.Authorization;

/// <summary>
/// Agrupación de permisos en la UI de roles (docs/Auth). Opt-in.
/// </summary>
public interface IPermissionModule
{
    static abstract string Id { get; }
    static abstract string Label { get; }
    static virtual string? Description => null;
    static virtual int Order => 0;
    static virtual string? IconKey => null;
    static virtual string? RouteKey => null;
}
