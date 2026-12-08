import type { PermissionTuple } from "@/types/resource-actions.types";

export const paymentHolderPermissions = {
  view: {
    resource: "PaymentHolder",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"PaymentHolder">,
  create: {
    resource: "PaymentHolder",
    action: "Create",
  } as const satisfies PermissionTuple<"PaymentHolder">,
  update: {
    resource: "PaymentHolder",
    action: "Update",
  } as const satisfies PermissionTuple<"PaymentHolder">,
  archive: {
    resource: "PaymentHolder",
    action: "Archive",
  } as const satisfies PermissionTuple<"PaymentHolder">,
} as const;

/**
 * `changeStatus` y `refund` van aparte de `create` a propósito: quien registra un
 * abono no debería ser quien lo da por bueno contra el banco, ni quien autoriza
 * que salga plata.
 */
export const paymentPermissions = {
  view: {
    resource: "Payment",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Payment">,
  create: {
    resource: "Payment",
    action: "Create",
  } as const satisfies PermissionTuple<"Payment">,
  update: {
    resource: "Payment",
    action: "Update",
  } as const satisfies PermissionTuple<"Payment">,
  changeStatus: {
    resource: "Payment",
    action: "ChangeStatus",
  } as const satisfies PermissionTuple<"Payment">,
  refund: {
    resource: "Payment",
    action: "Refund",
  } as const satisfies PermissionTuple<"Payment">,
  archive: {
    resource: "Payment",
    action: "Archive",
  } as const satisfies PermissionTuple<"Payment">,
} as const;
