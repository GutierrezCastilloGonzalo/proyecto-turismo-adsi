using Auth.Domain.Authorization;
using Catalog.Domain.Authorization;

namespace Catalog.Domain.Authorization.Resources;

[PermissionDisplay("Idiomas", "Catálogo de idiomas del sistema (ISO 639-1 / BCP 47)")]
public sealed class LanguageResource : IResourceDefinition, IModuleScopedResource
{
    private LanguageResource() { }

    public static string ResourceName => "Language";
    public static string Module => CatalogPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver idiomas")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear idioma")]
        public const string Create = "Create";

        [PermissionDisplay("Editar idioma")]
        public const string Update = "Update";

        [PermissionDisplay("Definir idioma por defecto")]
        public const string SetDefault = "SetDefault";

        [PermissionDisplay("Archivar idioma")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar idioma")]
        public const string Delete = "Delete";
    }
}
