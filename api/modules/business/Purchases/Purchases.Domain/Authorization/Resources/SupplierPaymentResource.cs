using Auth.Domain.Authorization;

namespace Purchases.Domain.Authorization.Resources;

[PermissionDisplay("Pagos a proveedores", "Pagos registrados contra una orden de compra")]
public sealed class SupplierPaymentResource : IResourceDefinition, IModuleScopedResource
{
    private SupplierPaymentResource() { }

    public static string ResourceName => "SupplierPayment";
    public static string Module => PurchasesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver pagos a proveedores")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Registrar pago")]
        public const string Create = "Create";

        /// <summary>Va aparte de Create: anular mueve el saldo de una cuenta por pagar.</summary>
        [PermissionDisplay("Anular pago")]
        public const string Void = "Void";
    }
}
