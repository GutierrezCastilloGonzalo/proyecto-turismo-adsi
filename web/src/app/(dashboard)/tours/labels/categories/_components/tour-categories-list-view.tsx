"use client";

import { ToursAppTabs } from "@/app/(dashboard)/tours/_components/tours-app-tabs";
import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { LabelsTabs } from "../../_components/labels-tabs";
import { tourCategoryPermissions } from "../_constants/tour-category-permissions";
import { TourCategoriesUnauthorized } from "./tour-categories-unauthorized";
import { TourCategoryPageContent } from "./tour-category-page-content";

export function TourCategoriesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    tourCategoryPermissions.view.resource,
    tourCategoryPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Tours">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Tours">
        <TourCategoriesUnauthorized description="Necesitas el permiso TourCategory:ViewResource para ver las categorías." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Tours"
      pageDescription="Etiquetas para organizar y filtrar el catálogo de tours"
    >
      <div className="space-y-6">
        <ToursAppTabs />
        <LabelsTabs />
        <TourCategoryPageContent />
      </div>
    </PageContainer>
  );
}
