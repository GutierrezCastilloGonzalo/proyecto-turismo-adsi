import type { PermissionTuple } from "@/types/resource-actions.types";

export const accountPermissions = {
  view: {
    resource: "Account",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Account">,
  create: {
    resource: "Account",
    action: "Create",
  } as const satisfies PermissionTuple<"Account">,
  update: {
    resource: "Account",
    action: "Update",
  } as const satisfies PermissionTuple<"Account">,
  archive: {
    resource: "Account",
    action: "Archive",
  } as const satisfies PermissionTuple<"Account">,
  delete: {
    resource: "Account",
    action: "Archive",
  } as const satisfies PermissionTuple<"Account">,
} as const;

/** Role actions used from users views (assign / inspect roles). */
export const accountRolePermissions = {
  view: {
    resource: "Role",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Role">,
  update: {
    resource: "Role",
    action: "Update",
  } as const satisfies PermissionTuple<"Role">,
} as const;

export const usersPageAccessPermissions: PermissionTuple[] = [
  accountPermissions.view,
];
