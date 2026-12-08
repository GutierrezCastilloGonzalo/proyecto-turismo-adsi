"use client";

import { ToursAppTabs } from "@/app/(dashboard)/tours/_components/tours-app-tabs";
import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { LabelsTabs } from "../../_components/labels-tabs";
import { tagPermissions } from "../_constants/tag-permissions";
import { TagPageContent } from "./tag-page-content";
import { TagsUnauthorized } from "./tags-unauthorized";

export function TagsListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    tagPermissions.view.resource,
    tagPermissions.view.action,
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
        <TagsUnauthorized description="Necesitas el permiso Tag:ViewResource para ver las palabras clave." />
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
        <TagPageContent />
      </div>
    </PageContainer>
  );
}
