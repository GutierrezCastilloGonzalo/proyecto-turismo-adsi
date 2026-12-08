"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { servicePermissions } from "../_constants/service-permissions";
import { ServicesPageContent } from "./services-page-content";
import { ServicesUnauthorized } from "./services-unauthorized";

export function ServicesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    servicePermissions.view.resource,
    servicePermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Servicios">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Servicios">
        <ServicesUnauthorized description="Necesitas el permiso Service:ViewResource para ver los servicios." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Servicios"
      pageDescription="Servicios atómicos reutilizables: entradas, guiados, traslados"
    >
      <ServicesPageContent />
    </PageContainer>
  );
}
