"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { servicePermissions } from "../_constants/service-permissions";
import { useService } from "../_hooks/use-service";
import { serviceDisplayName } from "../_types/service";
import { ActivateServiceDialog } from "./activate-service-dialog";
import { ArchiveServiceDialog } from "./archive-service-dialog";
import { DeleteServiceDialog } from "./delete-service-dialog";
import { ServiceForm } from "./service-form";
import { ServiceStatusBadge } from "./service-status-badge";
import { ServiceSuppliersBand } from "./service-suppliers-band";
import { ServicesUnauthorized } from "./services-unauthorized";

type ServiceEditViewProps = {
  serviceId: string;
};

export function ServiceEditView({ serviceId }: ServiceEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el servicio">
      <ServiceEditViewBody serviceId={serviceId} />
    </QueryPageErrorBoundary>
  );
}

function ServiceEditViewBody({ serviceId }: ServiceEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    servicePermissions.update.resource,
    servicePermissions.update.action,
  );
  const canView = canAccessPermission(
    servicePermissions.view.resource,
    servicePermissions.view.action,
  );
  const canArchive = canAccessPermission(
    servicePermissions.archive.resource,
    servicePermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    servicePermissions.delete.resource,
    servicePermissions.delete.action,
  );

  const {
    data: service,
    isLoading,
    isError,
    refetch,
  } = useService(serviceId, canView);
  const name = service ? serviceDisplayName(service) : null;

  useBreadcrumbOverride({
    pattern: "/services/[serviceId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar servicio" : "Servicio";

  if (authLoading || isLoading) {
    return (
      <PageContainer isLoading pageTitle={heading}>
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle={heading}>
        <ServicesUnauthorized description="Necesitas el permiso Service:ViewResource para ver este servicio." />
      </PageContainer>
    );
  }

  if (isError || !service) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el servicio.
          </p>
          <Button
            type="button"
            variant="outline"
            className="mt-3"
            onClick={() => {
              void refetch();
            }}
          >
            Reintentar
          </Button>
        </div>
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {heading}
          <ServiceStatusBadge isActive={service.isActive} />
        </span>
      }
      pageDescription={name ?? "Servicio sin nombre en español"}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && service.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !service.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setActivateOpen(true)}
            >
              <RotateCcwIcon data-icon="inline-start" />
              Reactivar
            </Button>
          ) : null}
          {canDelete ? (
            <Button
              type="button"
              variant="destructive"
              onClick={() => setDeleteOpen(true)}
            >
              <Trash2Icon data-icon="inline-start" />
              Eliminar
            </Button>
          ) : null}
        </div>
      }
    >
      {!service.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este servicio está archivado. Puedes editarlo, reactivarlo o
          eliminarlo.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este servicio no tiene nombre en español. Se cargó por fuera de la
          aplicación; guardá el formulario para completarlo.
        </div>
      ) : null}

      <ServiceForm mode={canUpdate ? "edit" : "view"} service={service} />

      <ServiceSuppliersBand serviceId={serviceId} />

      <ArchiveServiceDialog
        service={service}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateServiceDialog
        service={service}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteServiceDialog
        service={service}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
