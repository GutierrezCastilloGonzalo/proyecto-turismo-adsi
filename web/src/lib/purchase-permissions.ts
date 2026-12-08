import type { PermissionTuple } from "@/types/resource-actions.types";

/**
 * Órdenes de compra a proveedores (módulo Purchases). Van en `lib/` y no en una
 * feature porque las usan el itinerario de la reserva, su pestaña Compras y la
 * página de cuentas por pagar.
 */
export const purchaseOrderPermissions = {
  view: {
    resource: "PurchaseOrder",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"PurchaseOrder">,
  create: {
    resource: "PurchaseOrder",
    action: "Create",
  } as const satisfies PermissionTuple<"PurchaseOrder">,
  update: {
    resource: "PurchaseOrder",
    action: "Update",
  } as const satisfies PermissionTuple<"PurchaseOrder">,
  changeStatus: {
    resource: "PurchaseOrder",
    action: "ChangeStatus",
  } as const satisfies PermissionTuple<"PurchaseOrder">,
  cancel: {
    resource: "PurchaseOrder",
    action: "Cancel",
  } as const satisfies PermissionTuple<"PurchaseOrder">,
} as const;

/**
 * Pagos a proveedores y cuentas por pagar. Son de administración/contabilidad:
 * el Asesor no los tiene, y ve los pagos de una orden sólo como lectura (vienen
 * en el detalle de la orden, que pide `PurchaseOrder:ViewResource`).
 */
export const supplierPaymentPermissions = {
  view: {
    resource: "SupplierPayment",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"SupplierPayment">,
  create: {
    resource: "SupplierPayment",
    action: "Create",
  } as const satisfies PermissionTuple<"SupplierPayment">,
  void: {
    resource: "SupplierPayment",
    action: "Void",
  } as const satisfies PermissionTuple<"SupplierPayment">,
} as const;
