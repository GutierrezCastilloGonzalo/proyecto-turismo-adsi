import type { PermissionTuple } from "@/types/resource-actions.types";

export const incidentPermissions = {
  view: {
    resource: "Incident",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Incident">,
  create: {
    resource: "Incident",
    action: "Create",
  } as const satisfies PermissionTuple<"Incident">,
  changeStatus: {
    resource: "Incident",
    action: "ChangeStatus",
  } as const satisfies PermissionTuple<"Incident">,
} as const;
