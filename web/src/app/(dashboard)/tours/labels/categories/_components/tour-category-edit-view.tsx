"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tourCategoryPermissions } from "../_constants/tour-category-permissions";
import { useTourCategory } from "../_hooks/use-tour-category";
import { tourCategoryDisplayName } from "../_types/tour-category";
import { ActivateTourCategoryDialog } from "./activate-tour-category-dialog";
import { ArchiveTourCategoryDialog } from "./archive-tour-category-dialog";
import { DeleteTourCategoryDialog } from "./delete-tour-category-dialog";
import { TourCategoriesUnauthorized } from "./tour-categories-unauthorized";
import { TourCategoryForm } from "./tour-category-form";
import { TourCategoryStatusBadge } from "./tour-category-status-badge";

type TourCategoryEditViewProps = {
  tourCategoryId: string;
};

export function TourCategoryEditView({
  tourCategoryId,
}: TourCategoryEditViewProps) {
  return (
    <QueryPageErrorBoundary label="la categoría">
      <TourCategoryEditViewBody tourCategoryId={tourCategoryId} />
    </QueryPageErrorBoundary>
  );
}

function TourCategoryEditViewBody({
  tourCategoryId,
}: TourCategoryEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    tourCategoryPermissions.update.resource,
    tourCategoryPermissions.update.action,
  );
  const canView = canAccessPermission(
    tourCategoryPermissions.view.resource,
    tourCategoryPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    tourCategoryPermissions.archive.resource,
    tourCategoryPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tourCategoryPermissions.delete.resource,
    tourCategoryPermissions.delete.action,
  );

  const {
    data: tourCategory,
    isLoading,
    isError,
    refetch,
  } = useTourCategory(tourCategoryId, canView);
  const name = tourCategory ? tourCategoryDisplayName(tourCategory) : null;

  useBreadcrumbOverride({
    pattern: "/tours/labels/categories/[tourCategoryId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar categoría" : "Categoría";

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
        <TourCategoriesUnauthorized description="Necesitas el permiso TourCategory:ViewResource para ver esta categoría." />
      </PageContainer>
    );
  }

  if (isError || !tourCategory) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la categoría.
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
          <TourCategoryStatusBadge isActive={tourCategory.isActive} />
        </span>
      }
      pageDescription={name ?? "Categoría sin nombre en español"}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && tourCategory.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !tourCategory.isActive ? (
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
      {!tourCategory.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta categoría está archivada. Puedes editarla, reactivarla o
          eliminarla.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta categoría no tiene nombre en español. Se cargó por fuera de la
          aplicación; guardá el formulario para completarla.
        </div>
      ) : null}

      <TourCategoryForm
        mode={canUpdate ? "edit" : "view"}
        tourCategory={tourCategory}
      />

      <ArchiveTourCategoryDialog
        tourCategory={tourCategory}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateTourCategoryDialog
        tourCategory={tourCategory}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteTourCategoryDialog
        tourCategory={tourCategory}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
