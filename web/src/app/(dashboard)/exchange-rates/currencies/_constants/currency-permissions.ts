import type { PermissionTuple } from "@/types/resource-actions.types";

export const currencyPermissions = {
  view: {
    resource: "Currency",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Currency">,
  create: {
    resource: "Currency",
    action: "Create",
  } as const satisfies PermissionTuple<"Currency">,
  update: {
    resource: "Currency",
    action: "Update",
  } as const satisfies PermissionTuple<"Currency">,
  archive: {
    resource: "Currency",
    action: "Archive",
  } as const satisfies PermissionTuple<"Currency">,
  delete: {
    resource: "Currency",
    action: "Delete",
  } as const satisfies PermissionTuple<"Currency">,
  sync: {
    resource: "Currency",
    action: "Sync",
  } as const satisfies PermissionTuple<"Currency">,
} as const;

export const currenciesPageAccessPermissions: PermissionTuple[] = [
  currencyPermissions.view,
];
