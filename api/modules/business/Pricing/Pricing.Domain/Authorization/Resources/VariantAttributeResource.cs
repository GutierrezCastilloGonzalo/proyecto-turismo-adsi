using Auth.Domain.Authorization;

namespace Pricing.Domain.Authorization.Resources;

[PermissionDisplay(
    "Ejes de variación",
    "Catálogo global de ejes y valores con los que varían los tours (modalidad, tipo de pasajero, nacionalidad, acomodación)"
)]
public sealed class VariantAttributeResource : IResourceDefinition, IModuleScopedResource
{
    private VariantAttributeResource() { }

    public static string ResourceName => "VariantAttribute";
    public static string Module => PricingPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver ejes")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear eje o valor")]
        public const string Create = "Create";

        [PermissionDisplay("Editar eje o valor")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar eje o valor")]
        public const string Archive = "Archive";
    }
}
