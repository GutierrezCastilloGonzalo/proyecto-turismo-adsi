"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { servicePermissions } from "../_constants/service-permissions";
import { ServiceForm } from "./service-form";
import { ServicesUnauthorized } from "./services-unauthorized";

export function ServiceCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    servicePermissions.create.resource,
    servicePermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/services/new",
    label: "Nuevo servicio",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo servicio">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo servicio">
        <ServicesUnauthorized description="Necesitas el permiso Service:Create para crear servicios." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo servicio"
      pageDescription="Nombre del servicio"
    >
      <ServiceForm mode="create" />
    </PageContainer>
  );
}
