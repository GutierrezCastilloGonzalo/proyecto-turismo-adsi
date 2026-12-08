using Auth.Domain.Authorization;

namespace Pricing.Domain.Authorization.Resources;

[PermissionDisplay(
    "Tipos de Cambio",
    "Registro histórico y diario de tipos de cambio entre divisas"
)]
public sealed class ExchangeRateResource : IResourceDefinition, IModuleScopedResource
{
    private ExchangeRateResource() { }

    public static string ResourceName => "ExchangeRate";
    public static string Module => PricingPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver tipos de cambio")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear tipo de cambio")]
        public const string Create = "Create";

        [PermissionDisplay("Editar tipo de cambio")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar / Desactivar tipo de cambio")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar tipo de cambio")]
        public const string Delete = "Delete";

        [PermissionDisplay("Sincronizar tipo de cambio (BCRP)")]
        public const string Sync = "Sync";
    }
}
