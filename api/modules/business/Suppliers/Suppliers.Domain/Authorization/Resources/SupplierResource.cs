using Auth.Domain.Authorization;
using Suppliers.Domain.Authorization;

namespace Suppliers.Domain.Authorization.Resources;

[PermissionDisplay(
    "Proveedores",
    "Directorio maestro de proveedores (hoteles, guías, transportes…)"
)]
public sealed class SupplierResource : IResourceDefinition, IModuleScopedResource
{
    private SupplierResource() { }

    public static string ResourceName => "Supplier";
    public static string Module => SuppliersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver proveedores")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear proveedor")]
        public const string Create = "Create";

        [PermissionDisplay("Editar proveedor")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar proveedor")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar proveedor")]
        public const string Delete = "Delete";
    }
}
