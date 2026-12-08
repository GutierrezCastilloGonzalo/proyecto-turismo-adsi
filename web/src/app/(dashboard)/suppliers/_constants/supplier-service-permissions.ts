import type { PermissionTuple } from "@/types/resource-actions.types";

export const supplierServicePermissions = {
  view: {
    resource: "SupplierService",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"SupplierService">,
  create: {
    resource: "SupplierService",
    action: "Create",
  } as const satisfies PermissionTuple<"SupplierService">,
  update: {
    resource: "SupplierService",
    action: "Update",
  } as const satisfies PermissionTuple<"SupplierService">,
  delete: {
    resource: "SupplierService",
    action: "Delete",
  } as const satisfies PermissionTuple<"SupplierService">,
} as const;
