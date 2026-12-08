using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Tours", "Paquetes turísticos (días/noches y estado)")]
public sealed class TourResource : IResourceDefinition, IModuleScopedResource
{
    private TourResource() { }

    public static string ResourceName => "Tour";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver tours")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear tour")]
        public const string Create = "Create";

        [PermissionDisplay("Editar tour")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar tour")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar tour")]
        public const string Delete = "Delete";
    }
}
