import type { PermissionTuple } from "@/types/resource-actions.types";

export const entityTranslationPermissions = {
  view: {
    resource: "EntityTranslation",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"EntityTranslation">,
  create: {
    resource: "EntityTranslation",
    action: "Create",
  } as const satisfies PermissionTuple<"EntityTranslation">,
  update: {
    resource: "EntityTranslation",
    action: "Update",
  } as const satisfies PermissionTuple<"EntityTranslation">,
  delete: {
    resource: "EntityTranslation",
    action: "Delete",
  } as const satisfies PermissionTuple<"EntityTranslation">,
} as const;
