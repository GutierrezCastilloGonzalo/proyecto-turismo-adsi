import type { PermissionTuple } from "@/types/resource-actions.types";

export const exchangeRatePermissions = {
  view: {
    resource: "ExchangeRate",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"ExchangeRate">,
  create: {
    resource: "ExchangeRate",
    action: "Create",
  } as const satisfies PermissionTuple<"ExchangeRate">,
  update: {
    resource: "ExchangeRate",
    action: "Update",
  } as const satisfies PermissionTuple<"ExchangeRate">,
  archive: {
    resource: "ExchangeRate",
    action: "Archive",
  } as const satisfies PermissionTuple<"ExchangeRate">,
  delete: {
    resource: "ExchangeRate",
    action: "Delete",
  } as const satisfies PermissionTuple<"ExchangeRate">,
  sync: {
    resource: "ExchangeRate",
    action: "Sync",
  } as const satisfies PermissionTuple<"ExchangeRate">,
} as const;

export const exchangeRatesPageAccessPermissions: PermissionTuple[] = [
  exchangeRatePermissions.view,
];
