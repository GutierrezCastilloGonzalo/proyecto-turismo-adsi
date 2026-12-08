using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Servicios", "Servicios atómicos reutilizables (entradas, guiados, traslados)")]
public sealed class ServiceResource : IResourceDefinition, IModuleScopedResource
{
    private ServiceResource() { }

    public static string ResourceName => "Service";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver servicios")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear servicio")]
        public const string Create = "Create";

        [PermissionDisplay("Editar servicio")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar servicio")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar servicio")]
        public const string Delete = "Delete";
    }
}
