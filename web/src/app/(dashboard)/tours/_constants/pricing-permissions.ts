import type { PermissionTuple } from "@/types/resource-actions.types";

/**
 * `TourTariff` gobierna todo el tarifario del tour: cabecera, ejes, valores,
 * variantes y tramos. No hay recurso por tabla porque no se administran por
 * separado — se configuran siempre desde la ficha del tour.
 */
export const tariffPermissions = {
  view: {
    resource: "TourTariff",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"TourTariff">,
  create: {
    resource: "TourTariff",
    action: "Create",
  } as const satisfies PermissionTuple<"TourTariff">,
  update: {
    resource: "TourTariff",
    action: "Update",
  } as const satisfies PermissionTuple<"TourTariff">,
  archive: {
    resource: "TourTariff",
    action: "Archive",
  } as const satisfies PermissionTuple<"TourTariff">,
} as const;
