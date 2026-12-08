import type { PermissionTuple } from "@/types/resource-actions.types";

/**
 * Los valores no tienen recurso propio en el backend: cuelgan del eje y se
 * gobiernan con el mismo permiso. Por eso acá hay un solo mapa y no dos.
 */
export const variantAttributePermissions = {
  view: {
    resource: "VariantAttribute",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"VariantAttribute">,
  create: {
    resource: "VariantAttribute",
    action: "Create",
  } as const satisfies PermissionTuple<"VariantAttribute">,
  update: {
    resource: "VariantAttribute",
    action: "Update",
  } as const satisfies PermissionTuple<"VariantAttribute">,
  archive: {
    resource: "VariantAttribute",
    action: "Archive",
  } as const satisfies PermissionTuple<"VariantAttribute">,
} as const;
