"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { destinationPermissions } from "../_constants/destination-permissions";
import { useDestination } from "../_hooks/use-destination";
import { destinationDisplayName } from "../_types/destination";
import { ActivateDestinationDialog } from "./activate-destination-dialog";
import { ArchiveDestinationDialog } from "./archive-destination-dialog";
import { DeleteDestinationDialog } from "./delete-destination-dialog";
import { DestinationForm } from "./destination-form";
import { DestinationStatusBadge } from "./destination-status-badge";
import { DestinationsUnauthorized } from "./destinations-unauthorized";

type DestinationEditViewProps = {
  destinationId: string;
};

export function DestinationEditView({
  destinationId,
}: DestinationEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el destino">
      <DestinationEditViewBody destinationId={destinationId} />
    </QueryPageErrorBoundary>
  );
}

function DestinationEditViewBody({ destinationId }: DestinationEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    destinationPermissions.update.resource,
    destinationPermissions.update.action,
  );
  const canView = canAccessPermission(
    destinationPermissions.view.resource,
    destinationPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    destinationPermissions.archive.resource,
    destinationPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    destinationPermissions.delete.resource,
    destinationPermissions.delete.action,
  );

  const {
    data: destination,
    isLoading,
    isError,
    refetch,
  } = useDestination(destinationId, canView);
  const name = destination ? destinationDisplayName(destination) : null;

  useBreadcrumbOverride({
    pattern: "/tours/labels/destinations/[destinationId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar destino" : "Destino";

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
        <DestinationsUnauthorized description="Necesitas el permiso Destination:ViewResource para ver este destino." />
      </PageContainer>
    );
  }

  if (isError || !destination) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el destino.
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
          <DestinationStatusBadge isActive={destination.isActive} />
        </span>
      }
      pageDescription={name ?? "Destino sin nombre en español"}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && destination.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !destination.isActive ? (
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
      {!destination.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este destino está archivado. Puedes editarlo, reactivarlo o
          eliminarlo.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este destino no tiene nombre en español. Se cargó por fuera de la
          aplicación; guardá el formulario para completarlo.
        </div>
      ) : null}

      <DestinationForm
        mode={canUpdate ? "edit" : "view"}
        destination={destination}
      />

      <ArchiveDestinationDialog
        destination={destination}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateDestinationDialog
        destination={destination}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteDestinationDialog
        destination={destination}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
