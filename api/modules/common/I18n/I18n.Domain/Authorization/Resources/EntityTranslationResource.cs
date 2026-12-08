using Auth.Domain.Authorization;

namespace I18n.Domain.Authorization.Resources;

[PermissionDisplay("Traducciones", "Gestionar las traducciones multi-idioma de los catálogos")]
public sealed class EntityTranslationResource : IResourceDefinition, IModuleScopedResource
{
    private EntityTranslationResource() { }

    public static string ResourceName => "EntityTranslation";
    public static string Module => I18nPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver traducciones")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear traducción")]
        public const string Create = "Create";

        [PermissionDisplay("Editar traducción")]
        public const string Update = "Update";

        [PermissionDisplay("Activar / Desactivar")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar traducción")]
        public const string Delete = "Delete";
    }
}
