"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { tourPermissions } from "../_constants/tour-permissions";
import { ToursAppTabs } from "./tours-app-tabs";
import { ToursPageContent } from "./tours-page-content";
import { ToursUnauthorized } from "./tours-unauthorized";

export function ToursListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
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
        <ToursUnauthorized description="Necesitas el permiso Tour:ViewResource para ver los tours." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Tours"
      pageDescription="Paquetes turísticos: duración y estado"
    >
      <div className="space-y-6">
        <ToursAppTabs />
        <ToursPageContent />
      </div>
    </PageContainer>
  );
}
