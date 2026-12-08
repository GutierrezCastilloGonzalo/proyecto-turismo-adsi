namespace Auth.Domain.Authorization.Resources;

using Auth.Domain.Authorization;

[PermissionDisplay("Roles", "Gestionar roles y permisos del sistema")]
public sealed class RoleResource : IResourceDefinition, IModuleScopedResource
{
    private RoleResource() { }

    public static string ResourceName => "Role";
    public static string Module => AuthPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver roles")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Archivar rol")]
        public const string Archive = "Archive";

        [PermissionDisplay("Crear rol")]
        public const string Create = "Create";

        [PermissionDisplay("Editar rol")]
        public const string Update = "Update";

        [PermissionDisplay("Eliminar rol")]
        public const string Delete = "Delete";
    }
}
