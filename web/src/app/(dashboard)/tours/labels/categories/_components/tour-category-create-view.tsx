"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tourCategoryPermissions } from "../_constants/tour-category-permissions";
import { TourCategoriesUnauthorized } from "./tour-categories-unauthorized";
import { TourCategoryForm } from "./tour-category-form";

export function TourCategoryCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    tourCategoryPermissions.create.resource,
    tourCategoryPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/tours/labels/categories/new",
    label: "Nueva categoría",
    type: "replace-segment",
    segmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva categoría">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva categoría">
        <TourCategoriesUnauthorized description="Necesitas el permiso TourCategory:Create para crear categorías." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva categoría"
      pageDescription="Nombre de la categoría de tour"
    >
      <TourCategoryForm mode="create" />
    </PageContainer>
  );
}
