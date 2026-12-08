"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { tagPermissions } from "../_constants/tag-permissions";
import { useTag } from "../_hooks/use-tag";
import { tagDisplayName } from "../_types/tag";
import { ActivateTagDialog } from "./activate-tag-dialog";
import { ArchiveTagDialog } from "./archive-tag-dialog";
import { DeleteTagDialog } from "./delete-tag-dialog";
import { TagForm } from "./tag-form";
import { TagStatusBadge } from "./tag-status-badge";
import { TagsUnauthorized } from "./tags-unauthorized";

type TagEditViewProps = {
  tagId: string;
};

export function TagEditView({ tagId }: TagEditViewProps) {
  return (
    <QueryPageErrorBoundary label="la palabra clave">
      <TagEditViewBody tagId={tagId} />
    </QueryPageErrorBoundary>
  );
}

function TagEditViewBody({ tagId }: TagEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    tagPermissions.update.resource,
    tagPermissions.update.action,
  );
  const canView = canAccessPermission(
    tagPermissions.view.resource,
    tagPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    tagPermissions.archive.resource,
    tagPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tagPermissions.delete.resource,
    tagPermissions.delete.action,
  );

  const { data: tag, isLoading, isError, refetch } = useTag(tagId, canView);
  const name = tag ? tagDisplayName(tag) : null;

  useBreadcrumbOverride({
    pattern: "/tours/labels/tags/[tagId]",
    label: name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar palabra clave" : "Palabra clave";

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
        <TagsUnauthorized description="Necesitas el permiso Tag:ViewResource para ver esta palabra clave." />
      </PageContainer>
    );
  }

  if (isError || !tag) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el tag.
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
          <TagStatusBadge isActive={tag.isActive} />
        </span>
      }
      pageDescription={name ?? "Palabra clave sin nombre en español"}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && tag.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !tag.isActive ? (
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
      {!tag.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta palabra clave está archivada. Puedes editarla, reactivarla o
          eliminarla.
        </div>
      ) : null}

      {!name ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta palabra clave no tiene nombre en español. Se cargó por fuera de
          la aplicación; guardá el formulario para completarlo.
        </div>
      ) : null}

      <TagForm mode={canUpdate ? "edit" : "view"} tag={tag} />

      <ArchiveTagDialog
        tag={tag}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateTagDialog
        tag={tag}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteTagDialog
        tag={tag}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
