import type { PermissionTuple } from "@/types/resource-actions.types";

export const itineraryCostPermissions = {
  view: {
    resource: "ItineraryCost",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"ItineraryCost">,
  create: {
    resource: "ItineraryCost",
    action: "Create",
  } as const satisfies PermissionTuple<"ItineraryCost">,
  update: {
    resource: "ItineraryCost",
    action: "Update",
  } as const satisfies PermissionTuple<"ItineraryCost">,
  archive: {
    resource: "ItineraryCost",
    action: "Archive",
  } as const satisfies PermissionTuple<"ItineraryCost">,
  delete: {
    resource: "ItineraryCost",
    action: "Delete",
  } as const satisfies PermissionTuple<"ItineraryCost">,
} as const;
