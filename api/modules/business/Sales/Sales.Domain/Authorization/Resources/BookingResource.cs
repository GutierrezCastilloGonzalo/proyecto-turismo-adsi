using Auth.Domain.Authorization;
using Sales.Domain.Authorization;

namespace Sales.Domain.Authorization.Resources;

[PermissionDisplay("Reservas", "Cotizaciones y reservas de tours")]
public sealed class BookingResource : IResourceDefinition, IModuleScopedResource
{
    private BookingResource() { }

    public static string ResourceName => "Booking";
    public static string Module => SalesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver reservas")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear reserva")]
        public const string Create = "Create";

        [PermissionDisplay("Editar reserva")]
        public const string Update = "Update";

        [PermissionDisplay("Confirmar o cancelar reserva")]
        public const string ChangeStatus = "ChangeStatus";

        [PermissionDisplay("Revertir o revivir reserva")]
        public const string ReverseStatus = "ReverseStatus";
    }
}
