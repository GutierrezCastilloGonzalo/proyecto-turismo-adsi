import type { PermissionTuple } from "@/types/resource-actions.types";

export const bookingPermissions = {
  view: {
    resource: "Booking",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"Booking">,
  create: {
    resource: "Booking",
    action: "Create",
  } as const satisfies PermissionTuple<"Booking">,
  update: {
    resource: "Booking",
    action: "Update",
  } as const satisfies PermissionTuple<"Booking">,
  changeStatus: {
    resource: "Booking",
    action: "ChangeStatus",
  } as const satisfies PermissionTuple<"Booking">,
  reverseStatus: {
    resource: "Booking",
    action: "ReverseStatus",
  } as const satisfies PermissionTuple<"Booking">,
} as const;

export const bookingItemPermissions = {
  view: {
    resource: "BookingItem",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"BookingItem">,
  create: {
    resource: "BookingItem",
    action: "Create",
  } as const satisfies PermissionTuple<"BookingItem">,
  update: {
    resource: "BookingItem",
    action: "Update",
  } as const satisfies PermissionTuple<"BookingItem">,
  delete: {
    resource: "BookingItem",
    action: "Delete",
  } as const satisfies PermissionTuple<"BookingItem">,
} as const;

export const bookingsPageAccessPermissions: PermissionTuple[] = [
  bookingPermissions.view,
];
