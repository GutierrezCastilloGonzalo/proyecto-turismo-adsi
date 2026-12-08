namespace Auth.Domain.Authorization.Resources;

using Auth.Domain.Authorization;

[PermissionDisplay("Usuarios", "Gestionar cuentas de usuarios del panel")]
public sealed class AccountResource : IResourceDefinition, IModuleScopedResource
{
    private AccountResource() { }

    public static string ResourceName => "Account";
    public static string Module => AuthPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver usuarios")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear usuario")]
        public const string Create = "Create";

        [PermissionDisplay("Editar usuario")]
        public const string Update = "Update";

        [PermissionDisplay("Desactivar usuario")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar usuario")]
        public const string Delete = "Delete";
    }
}
