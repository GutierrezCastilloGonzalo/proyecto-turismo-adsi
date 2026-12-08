using Auth.Domain.Authorization;

namespace Purchases.Domain.Authorization;

public sealed class PurchasesPermissionModule : IPermissionModule
{
    private PurchasesPermissionModule() { }

    public static string Id => "Purchases";
    public static string Label => "Compras";
    public static string? Description =>
        "Órdenes de compra a proveedores generadas desde una reserva y los pagos hechos contra ellas.";
    public static int Order => 52;
    public static string? IconKey => "shopping-cart";
    public static string? RouteKey => "purchases";
}
