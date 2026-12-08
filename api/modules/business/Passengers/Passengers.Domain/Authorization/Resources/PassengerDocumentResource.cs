using Auth.Domain.Authorization;

namespace Passengers.Domain.Authorization.Resources;

/// <summary>
/// Permiso propio y no el de <c>Passenger</c>: quien carga pasaportes no tiene por qué poder
/// editar la ficha del pasajero, igual que ya se decidió para <c>PassengerResource</c> respecto de
/// <c>Booking</c>.
/// </summary>
[PermissionDisplay("Documentos de pasajero", "Pasaporte, DNI y demás documentos de viaje")]
public sealed class PassengerDocumentResource : IResourceDefinition, IModuleScopedResource
{
    private PassengerDocumentResource() { }

    public static string ResourceName => "PassengerDocument";
    public static string Module => PassengersPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver documentos")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Subir documento")]
        public const string Upload = "Upload";

        [PermissionDisplay("Eliminar documento")]
        public const string Delete = "Delete";
    }
}
