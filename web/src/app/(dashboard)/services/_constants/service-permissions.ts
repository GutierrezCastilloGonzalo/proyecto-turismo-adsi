import type { PermissionTuple } from "@/types/resource-actions.types";

export const servicePermissions = {
  view: {
    resource: "Service",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Service">,
  create: {
    resource: "Service",
    action: "Create",
  } as const satisfies PermissionTuple<"Service">,
  update: {
    resource: "Service",
    action: "Update",
  } as const satisfies PermissionTuple<"Service">,
  archive: {
    resource: "Service",
    action: "Archive",
  } as const satisfies PermissionTuple<"Service">,
  delete: {
    resource: "Service",
    action: "Delete",
  } as const satisfies PermissionTuple<"Service">,
} as const;

export const servicesPageAccessPermissions: PermissionTuple[] = [
  servicePermissions.view,
];
