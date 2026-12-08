"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { languagePermissions } from "../_constants/language-permissions";
import { LanguagesPageContent } from "./languages-page-content";
import { LanguagesUnauthorized } from "./languages-unauthorized";

export function LanguagesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    languagePermissions.view.resource,
    languagePermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Idiomas">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Idiomas">
        <LanguagesUnauthorized description="Necesitas el permiso Language:ViewResource para ver los idiomas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Idiomas"
      pageDescription="Catálogo de idiomas del sistema"
    >
      <LanguagesPageContent />
    </PageContainer>
  );
}
