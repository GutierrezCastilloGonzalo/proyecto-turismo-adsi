"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { recommendationPermissions } from "../_constants/recommendation-permissions";
import { useRecommendation } from "../_hooks/use-recommendation";
import { recommendationDisplayName } from "../_types/recommendation";
import { ActivateRecommendationDialog } from "./activate-recommendation-dialog";
import { ArchiveRecommendationDialog } from "./archive-recommendation-dialog";
import { DeleteRecommendationDialog } from "./delete-recommendation-dialog";
import { RecommendationForm } from "./recommendation-form";
import { RecommendationStatusBadge } from "./recommendation-status-badge";
import { RecommendationsUnauthorized } from "./recommendations-unauthorized";

type RecommendationEditViewProps = {
  recommendationId: string;
};

export function RecommendationEditView({
  recommendationId,
}: RecommendationEditViewProps) {
  return (
    <QueryPageErrorBoundary label="la recomendación">
      <RecommendationEditViewBody recommendationId={recommendationId} />
    </QueryPageErrorBoundary>
  );
}

function RecommendationEditViewBody({
  recommendationId,
}: RecommendationEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    recommendationPermissions.update.resource,
    recommendationPermissions.update.action,
  );
  const canView = canAccessPermission(
    recommendationPermissions.view.resource,
    recommendationPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    recommendationPermissions.archive.resource,
    recommendationPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    recommendationPermissions.delete.resource,
    recommendationPermissions.delete.action,
  );

  const {
    data: recommendation,
    isLoading,
    isError,
    refetch,
  } = useRecommendation(recommendationId, canView);
  const name = recommendation
    ? recommendationDisplayName(recommendation)
    : null;

  useBreadcrumbOverride({
    pattern: "/recommendations/[recommendationId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar recomendación" : "Recomendación";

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
        <RecommendationsUnauthorized description="Necesitas el permiso Recommendation:ViewResource para ver esta recomendación." />
      </PageContainer>
    );
  }

  if (isError || !recommendation) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la recomendación.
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
          <RecommendationStatusBadge isActive={recommendation.isActive} />
        </span>
      }
      pageDescription={name ?? "Recomendación sin nombre en español"}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && recommendation.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !recommendation.isActive ? (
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
      {!recommendation.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta recomendación está archivada. Puedes editarla, reactivarla o
          eliminarla.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta recomendación no tiene nombre en español. Se cargó por fuera de
          la aplicación; guardá el formulario para completarla.
        </div>
      ) : null}

      <RecommendationForm
        mode={canUpdate ? "edit" : "view"}
        recommendation={recommendation}
      />

      <ArchiveRecommendationDialog
        recommendation={recommendation}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateRecommendationDialog
        recommendation={recommendation}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteRecommendationDialog
        recommendation={recommendation}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
