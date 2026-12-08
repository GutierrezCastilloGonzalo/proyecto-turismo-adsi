"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { incidentPermissions } from "@/lib/incident-permissions";
import { IncidentsUnauthorized } from "./incidents-unauthorized";
import { IncidentsDataTable } from "./table/incidents-data-table";

export function IncidentsView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    incidentPermissions.view.resource,
    incidentPermissions.view.action,
  );
  const canManage = canAccessPermission(
    incidentPermissions.changeStatus.resource,
    incidentPermissions.changeStatus.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Incidencias">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Incidencias">
        <IncidentsUnauthorized />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Incidencias"
      pageDescription="Imprevistos operativos abiertos y su sobrecosto real."
    >
      <IncidentsDataTable canManage={canManage} />
    </PageContainer>
  );
}
