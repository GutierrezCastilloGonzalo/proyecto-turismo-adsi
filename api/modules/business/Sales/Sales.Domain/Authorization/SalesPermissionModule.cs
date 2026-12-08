using Auth.Domain.Authorization;

namespace Sales.Domain.Authorization;

public sealed class SalesPermissionModule : IPermissionModule
{
    private SalesPermissionModule() { }

    public static string Id => "Sales";
    public static string Label => "Comercial";
    public static string? Description => "Clientes (quien paga) y asesores de venta.";
    public static int Order => 40;
    public static string? IconKey => "handshake";
    public static string? RouteKey => "customers";
}
