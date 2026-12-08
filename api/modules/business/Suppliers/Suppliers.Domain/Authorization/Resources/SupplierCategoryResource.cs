using Auth.Domain.Authorization;
using Suppliers.Domain.Authorization;

namespace Suppliers.Domain.Authorization.Resources;

[PermissionDisplay(
    "Categorías de proveedores",
    "Clasificación de proveedores (hotel, guía, transporte…)"
)]
public sealed class SupplierCategoryResource : IResourceDefinition, IModuleScopedResource
{
    private SupplierCategoryResource() { }

    public static string ResourceName => "SupplierCategory";
    public static string Module => SuppliersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver categorías")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear categoría")]
        public const string Create = "Create";

        [PermissionDisplay("Editar categoría")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar categoría")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar categoría")]
        public const string Delete = "Delete";
    }
}
