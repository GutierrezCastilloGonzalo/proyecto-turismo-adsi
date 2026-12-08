import type { PermissionTuple } from "@/types/resource-actions.types";

export const tagPermissions = {
  view: {
    resource: "Tag",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Tag">,
  create: {
    resource: "Tag",
    action: "Create",
  } as const satisfies PermissionTuple<"Tag">,
  update: {
    resource: "Tag",
    action: "Update",
  } as const satisfies PermissionTuple<"Tag">,
  archive: {
    resource: "Tag",
    action: "Archive",
  } as const satisfies PermissionTuple<"Tag">,
  delete: {
    resource: "Tag",
    action: "Delete",
  } as const satisfies PermissionTuple<"Tag">,
} as const;

export const tagsPageAccessPermissions: PermissionTuple[] = [
  tagPermissions.view,
];
