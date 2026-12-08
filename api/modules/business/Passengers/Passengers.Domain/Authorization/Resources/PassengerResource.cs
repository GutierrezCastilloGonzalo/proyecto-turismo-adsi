using Auth.Domain.Authorization;

namespace Passengers.Domain.Authorization.Resources;

/// <summary>
/// Permiso propio y no el de <c>Booking</c>: quien carga pasaportes no tiene por qué poder editar
/// la venta.
/// </summary>
[PermissionDisplay("Pasajeros", "Quién viaja en cada línea de la reserva")]
public sealed class PassengerResource : IResourceDefinition, IModuleScopedResource
{
    private PassengerResource() { }

    public static string ResourceName => "Passenger";
    public static string Module => PassengersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver pasajeros")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Agregar pasajero")]
        public const string Create = "Create";

        [PermissionDisplay("Editar datos del pasajero")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar / Reactivar pasajero")]
        public const string Archive = "Archive";
    }
}
