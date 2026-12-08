using Auth.Domain.Authorization;
using Sales.Domain.Authorization;

namespace Sales.Domain.Authorization.Resources;

[PermissionDisplay("Motivos de reversión", "Catálogo de motivos para revertir o revivir reservas")]
public sealed class ReversalReasonResource : IResourceDefinition, IModuleScopedResource
{
    private ReversalReasonResource() { }

    public static string ResourceName => "ReversalReason";
    public static string Module => SalesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver motivos")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear motivo")]
        public const string Create = "Create";

        [PermissionDisplay("Editar motivo")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar motivo")]
        public const string Archive = "Archive";
    }
}
