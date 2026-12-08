"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { languagePermissions } from "../_constants/language-permissions";
import { LanguageForm } from "./language-form";
import { LanguagesUnauthorized } from "./languages-unauthorized";

export function LanguageCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    languagePermissions.create.resource,
    languagePermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/languages/new",
    label: "Nuevo idioma",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo idioma">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo idioma">
        <LanguagesUnauthorized description="Necesitas el permiso Language:Create para crear idiomas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo idioma"
      pageDescription="Código ISO 639-1 / BCP 47 y nombre"
    >
      <LanguageForm mode="create" />
    </PageContainer>
  );
}
