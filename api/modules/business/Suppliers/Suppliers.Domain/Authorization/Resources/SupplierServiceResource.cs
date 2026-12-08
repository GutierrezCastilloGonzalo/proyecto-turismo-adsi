using Auth.Domain.Authorization;
using Suppliers.Domain.Authorization;

namespace Suppliers.Domain.Authorization.Resources;

[PermissionDisplay("Tarifario de compra", "Costos netos pactados con cada proveedor por servicio")]
public sealed class SupplierServiceResource : IResourceDefinition, IModuleScopedResource
{
    private SupplierServiceResource() { }

    public static string ResourceName => "SupplierService";
    public static string Module => SuppliersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver tarifario de compra")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear tarifa de compra")]
        public const string Create = "Create";

        [PermissionDisplay("Editar tarifa de compra")]
        public const string Update = "Update";

        [PermissionDisplay("Eliminar tarifa de compra")]
        public const string Delete = "Delete";
    }
}
