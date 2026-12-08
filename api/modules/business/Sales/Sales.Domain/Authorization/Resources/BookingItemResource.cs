using Auth.Domain.Authorization;
using Sales.Domain.Authorization;

namespace Sales.Domain.Authorization.Resources;

[PermissionDisplay("Líneas de reserva", "Tarifas y extras elegidos dentro de una reserva")]
public sealed class BookingItemResource : IResourceDefinition, IModuleScopedResource
{
    private BookingItemResource() { }

    public static string ResourceName => "BookingItem";
    public static string Module => SalesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver líneas de reserva")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Agregar línea a la reserva")]
        public const string Create = "Create";

        [PermissionDisplay("Editar línea de la reserva")]
        public const string Update = "Update";

        [PermissionDisplay("Quitar línea de la reserva")]
        public const string Delete = "Delete";
    }
}
