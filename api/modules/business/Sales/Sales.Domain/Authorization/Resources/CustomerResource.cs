using Auth.Domain.Authorization;
using Sales.Domain.Authorization;

namespace Sales.Domain.Authorization.Resources;

[PermissionDisplay("Clientes", "Directorio de clientes (agencias o quien paga el tour)")]
public sealed class CustomerResource : IResourceDefinition, IModuleScopedResource
{
    private CustomerResource() { }

    public static string ResourceName => "Customer";
    public static string Module => SalesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver clientes")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear cliente")]
        public const string Create = "Create";

        [PermissionDisplay("Editar cliente")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar cliente")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar cliente")]
        public const string Delete = "Delete";
    }
}
