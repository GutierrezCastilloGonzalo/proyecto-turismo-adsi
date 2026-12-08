import type { PermissionTuple } from "@/types/resource-actions.types";

export const recommendationPermissions = {
  view: {
    resource: "Recommendation",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Recommendation">,
  create: {
    resource: "Recommendation",
    action: "Create",
  } as const satisfies PermissionTuple<"Recommendation">,
  update: {
    resource: "Recommendation",
    action: "Update",
  } as const satisfies PermissionTuple<"Recommendation">,
  archive: {
    resource: "Recommendation",
    action: "Archive",
  } as const satisfies PermissionTuple<"Recommendation">,
  delete: {
    resource: "Recommendation",
    action: "Delete",
  } as const satisfies PermissionTuple<"Recommendation">,
} as const;

export const recommendationsPageAccessPermissions: PermissionTuple[] = [
  recommendationPermissions.view,
];
