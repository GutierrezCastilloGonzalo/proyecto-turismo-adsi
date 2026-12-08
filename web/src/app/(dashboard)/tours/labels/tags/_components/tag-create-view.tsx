"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tagPermissions } from "../_constants/tag-permissions";
import { TagForm } from "./tag-form";
import { TagsUnauthorized } from "./tags-unauthorized";

export function TagCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    tagPermissions.create.resource,
    tagPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/tours/labels/tags/new",
    label: "Nueva palabra clave",
    type: "replace-segment",
    segmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva palabra clave">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva palabra clave">
        <TagsUnauthorized description="Necesitas el permiso Tag:Create para crear palabras clave." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva palabra clave"
      pageDescription="Nombre de la palabra clave"
    >
      <TagForm mode="create" />
    </PageContainer>
  );
}
