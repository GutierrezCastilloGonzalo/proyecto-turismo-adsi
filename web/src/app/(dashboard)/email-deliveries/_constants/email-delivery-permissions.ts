import type { PermissionTuple } from "@/types/resource-actions.types";

export const emailDeliveryPermissions = {
  view: {
    resource: "EmailDelivery",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"EmailDelivery">,
  retry: {
    resource: "EmailDelivery",
    action: "Retry",
  } as const satisfies PermissionTuple<"EmailDelivery">,
} as const;
