using Auth.Domain.Authorization;
using Suppliers.Domain.Authorization;

namespace Suppliers.Domain.Authorization.Resources;

[PermissionDisplay(
    "Costos de itinerario",
    "Plantillas de costo teórico por servicio y día de itinerario"
)]
public sealed class ItineraryCostResource : IResourceDefinition, IModuleScopedResource
{
    private ItineraryCostResource() { }

    public static string ResourceName => "ItineraryCost";
    public static string Module => SuppliersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver costos de itinerario")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear costo de itinerario")]
        public const string Create = "Create";

        [PermissionDisplay("Editar costo de itinerario")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar costo de itinerario")]
        public const string Archive = "Archive";

        [PermissionDisplay("Eliminar costo de itinerario")]
        public const string Delete = "Delete";
    }
}
