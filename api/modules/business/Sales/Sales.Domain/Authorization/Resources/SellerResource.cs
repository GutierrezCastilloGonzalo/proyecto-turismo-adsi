using Auth.Domain.Authorization;
using Sales.Domain.Authorization;

namespace Sales.Domain.Authorization.Resources;

[PermissionDisplay(
    "Asesores",
    "Asesores comerciales ligados a una persona (y opcionalmente a una cuenta)"
)]
public sealed class SellerResource : IResourceDefinition, IModuleScopedResource
{
    private SellerResource() { }

    public static string ResourceName => "Seller";
    public static string Module => SalesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver asesores")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear asesor")]
        public const string Create = "Create";

        [PermissionDisplay("Editar asesor")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar asesor")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar asesor")]
        public const string Delete = "Delete";
    }
}
