namespace Auth.Domain.Authorization;

/// <summary>Módulo Auth del panel (roles / cuentas).</summary>
public sealed class AuthPermissionModule : IPermissionModule
{
    private AuthPermissionModule() { }

    public static string Id => "Auth";
    public static string Label => "Acceso y seguridad";
    public static string? Description => "Cuentas del panel, roles y permisos";
    public static int Order => 10;
    public static string? IconKey => "shield";
    public static string? RouteKey => "users";
}
