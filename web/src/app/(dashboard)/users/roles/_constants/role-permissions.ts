import type { PermissionTuple } from "@/types/resource-actions.types";

export const rolePermissions = {
  view: {
    resource: "Role",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Role">,
  create: {
    resource: "Role",
    action: "Create",
  } as const satisfies PermissionTuple<"Role">,
  update: {
    resource: "Role",
    action: "Update",
  } as const satisfies PermissionTuple<"Role">,
  archive: {
    resource: "Role",
    action: "Archive",
  } as const satisfies PermissionTuple<"Role">,
  delete: {
    resource: "Role",
    action: "Delete",
  } as const satisfies PermissionTuple<"Role">,
} as const;

export const rolesPageAccessPermissions: PermissionTuple[] = [
  rolePermissions.view,
];
