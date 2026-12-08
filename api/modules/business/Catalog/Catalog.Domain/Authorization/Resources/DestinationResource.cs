using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Destinos", "Destinos maestros para clasificar tours por lugar")]
public sealed class DestinationResource : IResourceDefinition, IModuleScopedResource
{
    private DestinationResource() { }

    public static string ResourceName => "Destination";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver destinos")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear destino")]
        public const string Create = "Create";

        [PermissionDisplay("Editar destino")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar destino")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar destino")]
        public const string Delete = "Delete";
    }
}
