import type { PermissionTuple } from "@/types/resource-actions.types";

export const destinationPermissions = {
  view: {
    resource: "Destination",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Destination">,
  create: {
    resource: "Destination",
    action: "Create",
  } as const satisfies PermissionTuple<"Destination">,
  update: {
    resource: "Destination",
    action: "Update",
  } as const satisfies PermissionTuple<"Destination">,
  archive: {
    resource: "Destination",
    action: "Archive",
  } as const satisfies PermissionTuple<"Destination">,
  delete: {
    resource: "Destination",
    action: "Delete",
  } as const satisfies PermissionTuple<"Destination">,
} as const;

export const destinationsPageAccessPermissions: PermissionTuple[] = [
  destinationPermissions.view,
];
