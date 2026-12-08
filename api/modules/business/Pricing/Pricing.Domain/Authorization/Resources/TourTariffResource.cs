using Auth.Domain.Authorization;

namespace Pricing.Domain.Authorization.Resources;

[PermissionDisplay(
    "Tarifario por variantes",
    "Precio base por pasajero de un tour, los ejes por los que varía, sus variantes y los tramos por volumen"
)]
public sealed class TourTariffResource : IResourceDefinition, IModuleScopedResource
{
    private TourTariffResource() { }

    public static string ResourceName => "TourTariff";
    public static string Module => PricingPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver tarifario")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Configurar tarifario")]
        public const string Create = "Create";

        [PermissionDisplay("Editar tarifario")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar elementos del tarifario")]
        public const string Archive = "Archive";
    }
}
