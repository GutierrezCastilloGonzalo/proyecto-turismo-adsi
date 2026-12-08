using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay(
    "Categorías de tours",
    "Categorías maestras para clasificar tours (Trekking, Cultural, Aventura, etc.)"
)]
public sealed class TourCategoryResource : IResourceDefinition, IModuleScopedResource
{
    private TourCategoryResource() { }

    public static string ResourceName => "TourCategory";
    public static string Module => CatalogPermissionModule.Id;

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
