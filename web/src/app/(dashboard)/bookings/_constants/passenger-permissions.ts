import type { PermissionTuple } from "@/types/resource-actions.types";

/**
 * Permiso propio y no el de `Booking`: quien carga pasaportes no tiene por qué
 * poder editar la venta.
 */
export const passengerPermissions = {
  view: {
    resource: "Passenger",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Passenger">,
  create: {
    resource: "Passenger",
    action: "Create",
  } as const satisfies PermissionTuple<"Passenger">,
  update: {
    resource: "Passenger",
    action: "Update",
  } as const satisfies PermissionTuple<"Passenger">,
  archive: {
    resource: "Passenger",
    action: "Archive",
  } as const satisfies PermissionTuple<"Passenger">,
} as const;

/**
 * Permiso propio y no el de `Passenger`: quien carga pasaportes no tiene por
 * qué poder editar la ficha del pasajero.
 */
export const passengerDocumentPermissions = {
  view: {
    resource: "PassengerDocument",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"PassengerDocument">,
  upload: {
    resource: "PassengerDocument",
    action: "Upload",
  } as const satisfies PermissionTuple<"PassengerDocument">,
  delete: {
    resource: "PassengerDocument",
    action: "Delete",
  } as const satisfies PermissionTuple<"PassengerDocument">,
} as const;
