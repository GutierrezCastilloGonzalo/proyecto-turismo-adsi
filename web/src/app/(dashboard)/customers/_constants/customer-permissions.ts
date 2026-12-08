import type { PermissionTuple } from "@/types/resource-actions.types";

export const customerPermissions = {
  view: {
    resource: "Customer",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Customer">,
  create: {
    resource: "Customer",
    action: "Create",
  } as const satisfies PermissionTuple<"Customer">,
  update: {
    resource: "Customer",
    action: "Update",
  } as const satisfies PermissionTuple<"Customer">,
  archive: {
    resource: "Customer",
    action: "Archive",
  } as const satisfies PermissionTuple<"Customer">,
  delete: {
    resource: "Customer",
    action: "Delete",
  } as const satisfies PermissionTuple<"Customer">,
} as const;

export const customersPageAccessPermissions: PermissionTuple[] = [
  customerPermissions.view,
];
