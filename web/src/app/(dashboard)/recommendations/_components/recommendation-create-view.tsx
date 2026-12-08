"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { recommendationPermissions } from "../_constants/recommendation-permissions";
import { RecommendationForm } from "./recommendation-form";
import { RecommendationsUnauthorized } from "./recommendations-unauthorized";

export function RecommendationCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    recommendationPermissions.create.resource,
    recommendationPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/recommendations/new",
    label: "Nueva recomendación",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva recomendación">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva recomendación">
        <RecommendationsUnauthorized description="Necesitas el permiso Recommendation:Create para crear recomendaciones." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva recomendación"
      pageDescription="Nombre de la recomendación"
    >
      <RecommendationForm mode="create" />
    </PageContainer>
  );
}
