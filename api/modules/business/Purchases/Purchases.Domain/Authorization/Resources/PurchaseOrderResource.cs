using Auth.Domain.Authorization;

namespace Purchases.Domain.Authorization.Resources;

[PermissionDisplay(
    "Órdenes de compra",
    "Pedidos a proveedores generados desde los costos del itinerario de una reserva"
)]
public sealed class PurchaseOrderResource : IResourceDefinition, IModuleScopedResource
{
    private PurchaseOrderResource() { }

    public static string ResourceName => "PurchaseOrder";
    public static string Module => PurchasesPermissionModule.Id;

    public static class Actions
    {
        [PermissionDisplay("Ver órdenes de compra")]
        public const string ViewResource = "ViewResource";

        [PermissionDisplay("Generar órdenes de compra")]
        public const string Create = "Create";

        [PermissionDisplay("Editar borrador, notas y vencimiento")]
        public const string Update = "Update";

        [PermissionDisplay("Enviar o confirmar orden")]
        public const string ChangeStatus = "ChangeStatus";

        [PermissionDisplay("Anular orden")]
        public const string Cancel = "Cancel";
    }
}
