"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tourPermissions } from "../_constants/tour-permissions";
import { TourForm } from "./tour-form";
import { ToursUnauthorized } from "./tours-unauthorized";
import { UnsavedChangesProvider } from "./unsaved-changes-guard";

export function TourCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    tourPermissions.create.resource,
    tourPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/tours/new",
    label: "Nuevo tour",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo tour">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo tour">
        <ToursUnauthorized description="Necesitas el permiso Tour:Create para crear tours." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo tour"
      pageDescription="Nombre, descripción y duración"
    >
      <UnsavedChangesProvider>
        <TourForm mode="create" />
      </UnsavedChangesProvider>
    </PageContainer>
  );
}
