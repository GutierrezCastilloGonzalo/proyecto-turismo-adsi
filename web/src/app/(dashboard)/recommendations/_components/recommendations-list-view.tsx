"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { recommendationPermissions } from "../_constants/recommendation-permissions";
import { RecommendationsPageContent } from "./recommendations-page-content";
import { RecommendationsUnauthorized } from "./recommendations-unauthorized";

export function RecommendationsListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    recommendationPermissions.view.resource,
    recommendationPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Recomendaciones">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Recomendaciones">
        <RecommendationsUnauthorized description="Necesitas el permiso Recommendation:ViewResource para ver las recomendaciones." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Recomendaciones"
      pageDescription="Recomendaciones maestras para los tours"
    >
      <RecommendationsPageContent />
    </PageContainer>
  );
}
