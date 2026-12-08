"use client";

import {
  ArchiveIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
  StarIcon,
  Trash2Icon,
} from "lucide-react";
import Link from "next/link";
import type { ReactNode } from "react";
import { useState } from "react";

import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { useAuthorization } from "@/hooks/use-authorization";

import { languagePermissions } from "../../_constants/language-permissions";
import type { LanguageResponse } from "../../_types/language";
import { ActivateLanguageDialog } from "../activate-language-dialog";
import { ArchiveLanguageDialog } from "../archive-language-dialog";
import { DeleteLanguageDialog } from "../delete-language-dialog";
import { SetDefaultLanguageDialog } from "../set-default-language-dialog";

type LanguagesTableActionsProps = {
  language: LanguageResponse;
  currentDefault: LanguageResponse | null;
};

/**
 * Ítem que puede estar deshabilitado por una guarda de negocio.
 * Un DropdownMenuItem deshabilitado no dispara eventos de puntero, así que el disparador del
 * tooltip vive en un span que lo envuelve, no en el ítem.
 */
function GuardedItem({
  disabledReason,
  children,
}: {
  disabledReason: string | null;
  children: ReactNode;
}) {
  if (!disabledReason) return <>{children}</>;

  return (
    <Tooltip>
      <TooltipTrigger render={<span className="block" />}>
        {children}
      </TooltipTrigger>
      <TooltipContent side="left">{disabledReason}</TooltipContent>
    </Tooltip>
  );
}

export function LanguagesTableActions({
  language,
  currentDefault,
}: LanguagesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    languagePermissions.update.resource,
    languagePermissions.update.action,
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
  const canView = canAccessPermission(
    languagePermissions.view.resource,
    languagePermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [setDefaultOpen, setSetDefaultOpen] = useState(false);

  const hasMutations = canUpdate || canSetDefault || canArchive || canDelete;
  const detailHref = `/languages/${language.id}`;

  // Guardas de negocio: espejan las que impone el backend con 422.
  const setDefaultDisabledReason = language.isDefault
    ? "Ya es el idioma predeterminado."
    : !language.isActive
      ? "Un idioma archivado no puede ser el predeterminado."
      : null;
  const archiveDisabledReason = language.isDefault
    ? "El idioma predeterminado no se puede archivar."
    : null;
  const deleteDisabledReason = language.isDefault
    ? "El idioma predeterminado no se puede eliminar."
    : null;

  function handlePrefetch() {
    prefetch.language(language.id);
  }

  if (!hasMutations && !canView) {
    return null;
  }

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${language.code}`}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={handlePrefetch}
        onFocus={handlePrefetch}
      >
        <EyeIcon />
      </Button>
    );
  }

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          onClick={(event) => event.stopPropagation()}
          render={
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={`Acciones de ${language.code}`}
            />
          }
        >
          <MoreHorizontalIcon />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          align="end"
          className="w-56"
          onClick={(event) => event.stopPropagation()}
        >
          <DropdownMenuGroup>
            <DropdownMenuLabel>Acciones</DropdownMenuLabel>
            {canView || canUpdate ? (
              <DropdownMenuItem
                render={<Link href={detailHref} />}
                onMouseEnter={handlePrefetch}
                onFocus={handlePrefetch}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canSetDefault ? (
              <GuardedItem disabledReason={setDefaultDisabledReason}>
                <DropdownMenuItem
                  disabled={Boolean(setDefaultDisabledReason)}
                  onClick={() => setSetDefaultOpen(true)}
                >
                  <StarIcon />
                  Definir predeterminado
                </DropdownMenuItem>
              </GuardedItem>
            ) : null}
            {canArchive && language.isActive ? (
              <GuardedItem disabledReason={archiveDisabledReason}>
                <DropdownMenuItem
                  disabled={Boolean(archiveDisabledReason)}
                  onClick={() => setArchiveOpen(true)}
                >
                  <ArchiveIcon />
                  Archivar
                </DropdownMenuItem>
              </GuardedItem>
            ) : null}
            {canArchive && !language.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
          {canDelete ? (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuGroup>
                <GuardedItem disabledReason={deleteDisabledReason}>
                  <DropdownMenuItem
                    variant="destructive"
                    disabled={Boolean(deleteDisabledReason)}
                    onClick={() => setDeleteOpen(true)}
                  >
                    <Trash2Icon />
                    Eliminar
                  </DropdownMenuItem>
                </GuardedItem>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

      <SetDefaultLanguageDialog
        language={language}
        currentDefault={currentDefault}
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
      />
    </>
  );
}
