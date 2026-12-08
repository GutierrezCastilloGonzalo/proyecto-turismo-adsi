"use client";

import { ToursAppTabs } from "@/app/(dashboard)/tours/_components/tours-app-tabs";
import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { LabelsTabs } from "../../_components/labels-tabs";
import { destinationPermissions } from "../_constants/destination-permissions";
import { DestinationPageContent } from "./destination-page-content";
import { DestinationsUnauthorized } from "./destinations-unauthorized";

export function DestinationsListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    destinationPermissions.view.resource,
    destinationPermissions.view.action,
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
        <DestinationsUnauthorized description="Necesitas el permiso Destination:ViewResource para ver los destinos." />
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
        <DestinationPageContent />
      </div>
    </PageContainer>
  );
}
