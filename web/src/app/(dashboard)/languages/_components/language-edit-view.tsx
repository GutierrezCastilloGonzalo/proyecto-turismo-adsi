"use client";

import { ArchiveIcon, RotateCcwIcon, StarIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { languagePermissions } from "../_constants/language-permissions";
import { useLanguage } from "../_hooks/use-language";
import { ActivateLanguageDialog } from "./activate-language-dialog";
import { ArchiveLanguageDialog } from "./archive-language-dialog";
import { DeleteLanguageDialog } from "./delete-language-dialog";
import { LanguageForm } from "./language-form";
import { LanguageStatusBadge } from "./language-status-badge";
import { LanguagesUnauthorized } from "./languages-unauthorized";
import { SetDefaultLanguageDialog } from "./set-default-language-dialog";

type LanguageEditViewProps = {
  languageId: string;
};

export function LanguageEditView({ languageId }: LanguageEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el idioma">
      <LanguageEditViewBody languageId={languageId} />
    </QueryPageErrorBoundary>
  );
}

function LanguageEditViewBody({ languageId }: LanguageEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    languagePermissions.update.resource,
    languagePermissions.update.action,
  );
  const canView = canAccessPermission(
    languagePermissions.view.resource,
    languagePermissions.view.action,
  );
  const canSetDefault = canAccessPermission(
    languagePermissions.setDefault.resource,
    languagePermissions.setDefault.action,
  );
  const canArchive = canAccessPermission(
    languagePermissions.archive.resource,
    languagePermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    languagePermissions.delete.resource,
    languagePermissions.delete.action,
  );

  const {
    data: language,
    isLoading,
    isError,
    refetch,
  } = useLanguage(languageId, canView);

  useBreadcrumbOverride({
    pattern: "/languages/[languageId]",
    label: language?.code ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [setDefaultOpen, setSetDefaultOpen] = useState(false);

  const heading = canUpdate ? "Editar idioma" : "Idioma";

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
        <LanguagesUnauthorized description="Necesitas el permiso Language:ViewResource para ver este idioma." />
      </PageContainer>
    );
  }

  if (isError || !language) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el idioma.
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

  const setDefaultDisabledReason = language.isDefault
    ? "Ya es el idioma predeterminado."
    : !language.isActive
      ? "Un idioma archivado no puede ser el predeterminado."
      : null;

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {heading}
          <LanguageStatusBadge
            isActive={language.isActive}
            isDefault={language.isDefault}
          />
        </span>
      }
      pageDescription={`${language.code} — ${language.name}`}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canSetDefault ? (
            setDefaultDisabledReason ? (
              <Tooltip>
                <TooltipTrigger render={<span className="inline-block" />}>
                  <Button type="button" variant="outline" disabled>
                    <StarIcon data-icon="inline-start" />
                    Definir predeterminado
                  </Button>
                </TooltipTrigger>
                <TooltipContent side="bottom">
                  {setDefaultDisabledReason}
                </TooltipContent>
              </Tooltip>
            ) : (
              <Button
                type="button"
                variant="outline"
                onClick={() => setSetDefaultOpen(true)}
              >
                <StarIcon data-icon="inline-start" />
                Definir predeterminado
              </Button>
            )
          ) : null}
          {canArchive && language.isActive && !language.isDefault ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !language.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setActivateOpen(true)}
            >
              <RotateCcwIcon data-icon="inline-start" />
              Reactivar
            </Button>
          ) : null}
          {canDelete && !language.isDefault ? (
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
      {language.isDefault ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Éste es el idioma predeterminado del sistema. Para archivarlo o
          eliminarlo, primero define otro como predeterminado.
        </div>
      ) : null}

      {!language.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este idioma está archivado. Puedes editarlo, reactivarlo o eliminarlo.
          Su código sigue reservado, así que no se puede volver a crear.
        </div>
      ) : null}

      <LanguageForm mode={canUpdate ? "edit" : "view"} language={language} />

      <SetDefaultLanguageDialog
        language={language}
        currentDefault={null}
        open={setDefaultOpen}
        onOpenChange={setSetDefaultOpen}
      />
      <ArchiveLanguageDialog
        language={language}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateLanguageDialog
        language={language}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteLanguageDialog
        language={language}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
