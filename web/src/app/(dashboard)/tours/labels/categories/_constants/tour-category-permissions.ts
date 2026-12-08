import type { PermissionTuple } from "@/types/resource-actions.types";

export const tourCategoryPermissions = {
  view: {
    resource: "TourCategory",
    action: "ViewResource",
  } as const satisfies PermissionTuple<"TourCategory">,
  create: {
    resource: "TourCategory",
    action: "Create",
  } as const satisfies PermissionTuple<"TourCategory">,
  update: {
    resource: "TourCategory",
    action: "Update",
  } as const satisfies PermissionTuple<"TourCategory">,
  archive: {
    resource: "TourCategory",
    action: "Archive",
  } as const satisfies PermissionTuple<"TourCategory">,
  delete: {
    resource: "TourCategory",
    action: "Delete",
  } as const satisfies PermissionTuple<"TourCategory">,
} as const;

export const tourCategoriesPageAccessPermissions: PermissionTuple[] = [
  tourCategoryPermissions.view,
];
