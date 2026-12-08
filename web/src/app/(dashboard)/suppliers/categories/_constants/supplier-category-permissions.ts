import type { PermissionTuple } from "@/types/resource-actions.types";

export const supplierCategoryPermissions = {
  view: {
    resource: "SupplierCategory",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"SupplierCategory">,
  create: {
    resource: "SupplierCategory",
    action: "Create",
  } as const satisfies PermissionTuple<"SupplierCategory">,
  update: {
    resource: "SupplierCategory",
    action: "Update",
  } as const satisfies PermissionTuple<"SupplierCategory">,
  archive: {
    resource: "SupplierCategory",
    action: "Archive",
  } as const satisfies PermissionTuple<"SupplierCategory">,
  delete: {
    resource: "SupplierCategory",
    action: "Delete",
  } as const satisfies PermissionTuple<"SupplierCategory">,
} as const;

export const supplierCategoriesPageAccessPermissions: PermissionTuple[] = [
  supplierCategoryPermissions.view,
];
