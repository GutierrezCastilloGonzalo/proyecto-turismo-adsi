import type { PermissionTuple } from "@/types/resource-actions.types";

export const supplierPermissions = {
  view: {
    resource: "Supplier",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Supplier">,
  create: {
    resource: "Supplier",
    action: "Create",
  } as const satisfies PermissionTuple<"Supplier">,
  update: {
    resource: "Supplier",
    action: "Update",
  } as const satisfies PermissionTuple<"Supplier">,
  archive: {
    resource: "Supplier",
    action: "Archive",
  } as const satisfies PermissionTuple<"Supplier">,
  delete: {
    resource: "Supplier",
    action: "Delete",
  } as const satisfies PermissionTuple<"Supplier">,
} as const;

export const suppliersPageAccessPermissions: PermissionTuple[] = [
  supplierPermissions.view,
];
