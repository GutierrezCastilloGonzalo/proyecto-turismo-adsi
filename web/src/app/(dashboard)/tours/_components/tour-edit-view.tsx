"use client";

import { ArchiveIcon, CopyIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useSearchParams } from "next/navigation";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tourPermissions } from "../_constants/tour-permissions";
import { useTour } from "../_hooks/use-tour";
import { tourDisplayName, tourDuration } from "../_types/tour";
import { ActivateTourDialog } from "./activate-tour-dialog";
import { ArchiveTourDialog } from "./archive-tour-dialog";
import { DeleteTourDialog } from "./delete-tour-dialog";
import { DownloadTourGuideButton } from "./download-tour-guide-button";
import { DuplicateTourDialog } from "./duplicate-tour-dialog";
import { SUB_TABS } from "./pricing/tour-pricing-tabs";
import { TABS, TourDetailTabs } from "./tour-detail-tabs";
import { TourStatusBadge } from "./tour-status-badge";
import { ToursUnauthorized } from "./tours-unauthorized";

type TourEditViewProps = {
  tourId: string;
};

export function TourEditView({ tourId }: TourEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el tour">
      <TourEditViewBody tourId={tourId} />
    </QueryPageErrorBoundary>
  );
}

function TourEditViewBody({ tourId }: TourEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    tourPermissions.create.resource,
    tourPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    tourPermissions.update.resource,
    tourPermissions.update.action,
  );
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    tourPermissions.archive.resource,
    tourPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tourPermissions.delete.resource,
    tourPermissions.delete.action,
  );

  const { data: tour, isLoading, isError, refetch } = useTour(tourId, canView);
  const name = tour ? tourDisplayName(tour) : null;

  // Pestaña y sub-pestaña viven en la URL, así que la miga las refleja:
  // Tours › Camino Inca › Precios › Tarifario.
  const searchParams = useSearchParams();
  const tab = TABS.find((t) => t.value === searchParams.get("tab"));
  const subtab =
    tab?.value === "rates"
      ? SUB_TABS.find(
          (t) => t.value === (searchParams.get("subtab") ?? "costs"),
        )
      : undefined;
  const base = `/tours/${tourId}`;
  useBreadcrumbOverride({
    pattern: "/tours/[tourId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
    url: base,
    append: [
      ...(tab ? [{ title: tab.label, url: `${base}?tab=${tab.value}` }] : []),
      ...(subtab ? [{ title: subtab.label }] : []),
    ],
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [duplicateOpen, setDuplicateOpen] = useState(false);

  const heading = canUpdate ? "Editar tour" : "Tour";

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
        <ToursUnauthorized description="Necesitas el permiso Tour:ViewResource para ver este tour." />
      </PageContainer>
    );
  }

  if (isError || !tour) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el tour.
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

  const duration = tourDuration(tour);

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {heading}
          <TourStatusBadge isActive={tour.isActive} />
        </span>
      }
      pageDescription={name ? `${name} — ${duration}` : duration}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canView ? (
            <DownloadTourGuideButton
              tourId={tour.id}
              tourTitle={name ?? undefined}
            />
          ) : null}
          {canCreate ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setDuplicateOpen(true)}
            >
              <CopyIcon data-icon="inline-start" />
              Duplicar
            </Button>
          ) : null}
          {canArchive && tour.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !tour.isActive ? (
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
      {!tour.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este tour está archivado. Puedes editarlo, reactivarlo o eliminarlo.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este tour no tiene nombre en español. Se cargó por fuera de la
          aplicación; guardá el formulario para completarlo.
        </div>
      ) : null}

      <TourDetailTabs tour={tour} canUpdate={canUpdate} />

      <ArchiveTourDialog
        tour={tour}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateTourDialog
        tour={tour}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteTourDialog
        tour={tour}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
      {duplicateOpen ? (
        <DuplicateTourDialog
          tour={tour}
          open={duplicateOpen}
          onOpenChange={setDuplicateOpen}
        />
      ) : null}
    </PageContainer>
  );
}
