import type { PermissionTuple } from "@/types/resource-actions.types";

export const correspondencePermissions = {
  manageOwn: {
    resource: "Mailbox",
    action: "ManageOwn",
  } as const satisfies PermissionTuple<"Mailbox">,
} as const;
