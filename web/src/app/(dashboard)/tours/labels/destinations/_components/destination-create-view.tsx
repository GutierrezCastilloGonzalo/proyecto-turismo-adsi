"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { destinationPermissions } from "../_constants/destination-permissions";
import { DestinationForm } from "./destination-form";
import { DestinationsUnauthorized } from "./destinations-unauthorized";

export function DestinationCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    destinationPermissions.create.resource,
    destinationPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/tours/labels/destinations/new",
    label: "Nuevo destino",
    type: "replace-segment",
    segmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo destino">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo destino">
        <DestinationsUnauthorized description="Necesitas el permiso Destination:Create para crear destinos." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo destino"
      pageDescription="Nombre del destino"
    >
      <DestinationForm mode="create" />
    </PageContainer>
  );
}
