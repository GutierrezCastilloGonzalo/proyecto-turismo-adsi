using Auth.Domain.Authorization;

namespace Billing.Domain.Authorization.Resources;

[PermissionDisplay("Abonos", "Pagos y devoluciones registrados contra un titular de pago")]
public sealed class PaymentResource : IResourceDefinition, IModuleScopedResource
{
    private PaymentResource() { }

    public static string ResourceName => "Payment";
    public static string Module => BillingPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver abonos")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Registrar abono")]
        public const string Create = "Create";

        [PermissionDisplay("Editar abono en verificación")]
        public const string Update = "Update";

        /// <summary>
        /// Va aparte de <see cref="Create"/> a propósito: quien registra el abono no debería ser
        /// quien lo da por bueno contra el banco.
        /// </summary>
        [PermissionDisplay("Aprobar o rechazar abono")]
        public const string ChangeStatus = "ChangeStatus";

        [PermissionDisplay("Registrar devolución")]
        public const string Refund = "Refund";

        [PermissionDisplay("Archivar / Reactivar abono")]
        public const string Archive = "Archive";
    }
}
