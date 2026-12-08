using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Tags", "Etiquetas libres para clasificar tours")]
public sealed class TagResource : IResourceDefinition, IModuleScopedResource
{
    private TagResource() { }

    public static string ResourceName => "Tag";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver tags")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear tag")]
        public const string Create = "Create";

        [PermissionDisplay("Editar tag")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar tag")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar tag")]
        public const string Delete = "Delete";
    }
}
