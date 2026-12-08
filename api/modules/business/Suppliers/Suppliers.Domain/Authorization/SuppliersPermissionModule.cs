using Auth.Domain.Authorization;

namespace Suppliers.Domain.Authorization;

public sealed class SuppliersPermissionModule : IPermissionModule
{
    private SuppliersPermissionModule() { }

    public static string Id => "Suppliers";
    public static string Label => "Proveedores";
    public static string? Description => "Directorio de proveedores y categorías.";
    public static int Order => 30;
    public static string? IconKey => "truck";
    public static string? RouteKey => "suppliers";
}
