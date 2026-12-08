"use client";

import {
  ArchiveIcon,
  CopyIcon,
  EyeIcon,
  FileTextIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
  Trash2Icon,
} from "lucide-react";
import Link from "next/link";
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
import { useAuthorization } from "@/hooks/use-authorization";

import { tourPermissions } from "../../_constants/tour-permissions";
import type { TourPdfLocale } from "../../_hooks/use-download-tour-guide";
import { type TourResponse, tourDisplayName } from "../../_types/tour";
import { ActivateTourDialog } from "../activate-tour-dialog";
import { ArchiveTourDialog } from "../archive-tour-dialog";
import { DeleteTourDialog } from "../delete-tour-dialog";
import { DuplicateTourDialog } from "../duplicate-tour-dialog";
import { TourGuidePdfPreviewDialog } from "../tour-guide-pdf-preview-dialog";

type ToursTableActionsProps = {
  tour: TourResponse;
};

export function ToursTableActions({ tour }: ToursTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canCreate = canAccessPermission(
    tourPermissions.create.resource,
    tourPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    tourPermissions.update.resource,
    tourPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    tourPermissions.archive.resource,
    tourPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tourPermissions.delete.resource,
    tourPermissions.delete.action,
  );
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [duplicateOpen, setDuplicateOpen] = useState(false);
  const [pdfPreviewOpen, setPdfPreviewOpen] = useState(false);
  const [pdfPreviewLocale, setPdfPreviewLocale] = useState<TourPdfLocale>("es");

  const openPdfPreview = () => {
    setPdfPreviewLocale("es");
    setPdfPreviewOpen(true);
  };

  const hasMutations = canCreate || canUpdate || canArchive || canDelete;
  const detailHref = `/tours/${tour.id}`;
  const label = tourDisplayName(tour) ?? "tour sin nombre";

  function handlePrefetch() {
    prefetch.tour(tour.id);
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
        aria-label={`Ver ${label}`}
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
              aria-label={`Acciones de ${label}`}
            />
          }
        >
          <MoreHorizontalIcon />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          align="end"
          className="w-44"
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
            {canView ? (
              <DropdownMenuItem onClick={openPdfPreview}>
                <FileTextIcon />
                Guía (PDF)
              </DropdownMenuItem>
            ) : null}
            {canCreate ? (
              <DropdownMenuItem onClick={() => setDuplicateOpen(true)}>
                <CopyIcon />
                Duplicar
              </DropdownMenuItem>
            ) : null}
            {canArchive && tour.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !tour.isActive ? (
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
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => setDeleteOpen(true)}
                >
                  <Trash2Icon />
                  Eliminar
                </DropdownMenuItem>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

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
      />
      {duplicateOpen ? (
        <DuplicateTourDialog
          tour={tour}
          open={duplicateOpen}
          onOpenChange={setDuplicateOpen}
        />
      ) : null}
      {pdfPreviewOpen ? (
        <TourGuidePdfPreviewDialog
          open={pdfPreviewOpen}
          onOpenChange={setPdfPreviewOpen}
          tourId={tour.id}
          tourTitle={label}
          locale={pdfPreviewLocale}
          onLocaleChange={setPdfPreviewLocale}
        />
      ) : null}
    </>
  );
}
