import type { PermissionTuple } from "@/types/resource-actions.types";

export const tourPermissions = {
  view: {
    resource: "Tour",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Tour">,
  create: {
    resource: "Tour",
    action: "Create",
  } as const satisfies PermissionTuple<"Tour">,
  update: {
    resource: "Tour",
    action: "Update",
  } as const satisfies PermissionTuple<"Tour">,
  archive: {
    resource: "Tour",
    action: "Archive",
  } as const satisfies PermissionTuple<"Tour">,
  delete: {
    resource: "Tour",
    action: "Delete",
  } as const satisfies PermissionTuple<"Tour">,
} as const;

export const toursPageAccessPermissions: PermissionTuple[] = [
  tourPermissions.view,
];
