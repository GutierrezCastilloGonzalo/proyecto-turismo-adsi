using Auth.Domain.Authorization;

namespace Billing.Domain.Authorization.Resources;

[PermissionDisplay("Titulares de Pago", "Quién responde por el pago de una reserva y por cuánto")]
public sealed class PaymentHolderResource : IResourceDefinition, IModuleScopedResource
{
    private PaymentHolderResource() { }

    public static string ResourceName => "PaymentHolder";
    public static string Module => BillingPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver titulares de pago")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Crear titular de pago")]
        public const string Create = "Create";

        [PermissionDisplay("Editar titular y su monto asignado")]
        public const string Update = "Update";

        [PermissionDisplay("Archivar / Reactivar titular")]
        public const string Archive = "Archive";
    }
}
