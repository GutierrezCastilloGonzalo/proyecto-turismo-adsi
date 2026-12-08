import type { PermissionTuple } from "@/types/resource-actions.types";

export const sellerPermissions = {
  view: {
    resource: "Seller",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Seller">,
  create: {
    resource: "Seller",
    action: "Create",
  } as const satisfies PermissionTuple<"Seller">,
  update: {
    resource: "Seller",
    action: "Update",
  } as const satisfies PermissionTuple<"Seller">,
  archive: {
    resource: "Seller",
    action: "Archive",
  } as const satisfies PermissionTuple<"Seller">,
  delete: {
    resource: "Seller",
    action: "Delete",
  } as const satisfies PermissionTuple<"Seller">,
} as const;

export const sellersPageAccessPermissions: PermissionTuple[] = [
  sellerPermissions.view,
];
