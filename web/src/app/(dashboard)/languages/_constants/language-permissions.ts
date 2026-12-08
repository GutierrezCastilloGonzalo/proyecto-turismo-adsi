import type { PermissionTuple } from "@/types/resource-actions.types";

export const languagePermissions = {
  view: {
    resource: "Language",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Language">,
  create: {
    resource: "Language",
    action: "Create",
  } as const satisfies PermissionTuple<"Language">,
  update: {
    resource: "Language",
    action: "Update",
  } as const satisfies PermissionTuple<"Language">,
  setDefault: {
    resource: "Language",
    action: "SetDefault",
  } as const satisfies PermissionTuple<"Language">,
  archive: {
    resource: "Language",
    action: "Archive",
  } as const satisfies PermissionTuple<"Language">,
  delete: {
    resource: "Language",
    action: "Delete",
  } as const satisfies PermissionTuple<"Language">,
} as const;

export const languagesPageAccessPermissions: PermissionTuple[] = [
  languagePermissions.view,
];
