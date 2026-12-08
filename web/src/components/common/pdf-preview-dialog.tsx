"use client";

import {
  AlertCircleIcon,
  DownloadIcon,
  ExternalLinkIcon,
  FileTextIcon,
  GlobeIcon,
  RefreshCwIcon,
} from "lucide-react";
import type { ReactNode } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Spinner } from "@/components/ui/spinner";
import { usePdfPreview } from "@/hooks/use-pdf-preview";

export type PdfLocaleOption = {
  value: string;
  label: string;
  shortLabel?: string;
};

export interface PdfPreviewDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Título visible en la cabecera del diálogo. */
  title: string;
  /** Subtítulo opcional (código de reserva, nombre de tour, etc.). */
  description?: string;
  /** Ruta relativa (`/api/...`) o URL completa del documento PDF. */
  endpoint: string | null;
  /** Nombre de archivo de respaldo si el backend no envía `Content-Disposition`. */
  fallbackFileName: string;
  /** Mensaje de error amigable si falla la generación. */
  errorMessage?: string;
  /** Mensaje mostrado mientras se genera la vista previa. */
  loadingMessage?: string;
  /** Título accesible del `<iframe>` que renderiza el PDF. */
  previewTitle?: string;
  /** Opciones opcionales de idioma para cambiar versión sin cerrar el diálogo. */
  locales?: readonly PdfLocaleOption[];
  locale?: string;
  onLocaleChange?: (locale: string) => void;
  /** Acciones adicionales opcionales en la barra superior del diálogo. */
  headerActions?: ReactNode;
  /** Mensaje opcional de confirmación al descargar. */
  downloadSuccessMessage?: string;
}

/**
 * Diálogo reutilizable de vista previa PDF con carga autenticada vía `blob:`,
 * cancelación automática al cerrar, cambio de idioma, reintento ante errores,
 * apertura en pestaña nueva y descarga directa.
 */
export function PdfPreviewDialog({
  open,
  onOpenChange,
  title,
  description,
  endpoint,
  fallbackFileName,
  errorMessage,
  loadingMessage = "Generando vista previa del PDF...",
  previewTitle,
  locales,
  locale,
  onLocaleChange,
  headerActions,
  downloadSuccessMessage,
}: PdfPreviewDialogProps) {
  const {
    status,
    isLoading,
    blobUrl,
    fileName,
    error,
    reload,
    download,
    openInNewTab,
  } = usePdfPreview({
    open,
    source: endpoint
      ? {
          endpoint,
          fallbackFileName,
          errorMessage,
        }
      : null,
    downloadSuccessMessage,
  });

  const hasLocaleSwitcher = Boolean(locales?.length) && Boolean(onLocaleChange);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        className="flex h-[90dvh] w-[96vw] max-w-6xl flex-col gap-3 overflow-hidden sm:max-w-5xl lg:max-w-6xl"
        onClick={(event) => event.stopPropagation()}
      >
        <DialogHeader className="gap-3 pr-8 sm:flex-row sm:items-start sm:justify-between">
          <div className="min-w-0 space-y-1">
            <DialogTitle className="truncate">{title}</DialogTitle>
            {description ? (
              <DialogDescription className="truncate">
                {description}
              </DialogDescription>
            ) : null}
          </div>

          <div className="flex shrink-0 flex-wrap items-center gap-1.5">
            {hasLocaleSwitcher ? (
              <div
                role="group"
                aria-label="Idioma del documento"
                className="inline-flex items-center rounded-lg border bg-muted/40 p-0.5"
              >
                {locales?.map((option) => {
                  const active = option.value === locale;
                  return (
                    <Button
                      key={option.value}
                      type="button"
                      variant={active ? "secondary" : "ghost"}
                      size="xs"
                      onClick={() => onLocaleChange?.(option.value)}
                      disabled={isLoading && active}
                    >
                      <GlobeIcon className="size-3" />
                      {option.shortLabel ?? option.label}
                    </Button>
                  );
                })}
              </div>
            ) : null}

            {headerActions}

            <Button
              type="button"
              variant="outline"
              size="icon-sm"
              onClick={reload}
              disabled={!endpoint || isLoading}
              title="Regenerar documento"
              aria-label="Regenerar documento"
            >
              <RefreshCwIcon
                className={isLoading ? "animate-spin" : undefined}
              />
            </Button>
          </div>
        </DialogHeader>

        <div className="relative flex min-h-0 flex-1 flex-col overflow-hidden rounded-lg border bg-muted/30">
          {isLoading ? (
            <div className="flex flex-1 flex-col items-center justify-center gap-2.5 p-6 text-center">
              <Spinner className="size-6 text-primary" />
              <p className="text-sm font-medium text-foreground">
                {loadingMessage}
              </p>
              <p className="max-w-sm text-xs text-muted-foreground">
                Esto puede tomar unos segundos mientras se maqueta el documento.
              </p>
            </div>
          ) : null}

          {status === "error" && error ? (
            <div className="flex flex-1 flex-col items-center justify-center gap-3 p-6 text-center">
              <div className="flex size-10 items-center justify-center rounded-full bg-destructive/10 text-destructive">
                <AlertCircleIcon className="size-5" />
              </div>
              <div className="space-y-1">
                <p className="text-sm font-medium text-foreground">
                  No se pudo cargar la vista previa
                </p>
                <p className="max-w-md text-xs text-muted-foreground">
                  {error}
                </p>
              </div>
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={reload}
              >
                <RefreshCwIcon data-icon="inline-start" />
                Reintentar
              </Button>
            </div>
          ) : null}

          {status === "ready" && blobUrl ? (
            <iframe
              src={blobUrl}
              title={previewTitle ?? title}
              className="h-full w-full flex-1 border-0 bg-white"
            />
          ) : null}
        </div>

        <DialogFooter className="items-center sm:justify-between">
          <div className="hidden min-w-0 items-center gap-1.5 text-xs text-muted-foreground sm:flex">
            {status === "ready" ? (
              <>
                <FileTextIcon className="size-3.5 shrink-0" />
                <span className="truncate" title={fileName}>
                  {fileName}
                </span>
              </>
            ) : null}
          </div>

          <div className="flex w-full flex-col-reverse gap-2 sm:w-auto sm:flex-row">
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
            >
              Cerrar
            </Button>
            <Button
              type="button"
              variant="outline"
              onClick={openInNewTab}
              disabled={!blobUrl || isLoading}
            >
              <ExternalLinkIcon data-icon="inline-start" />
              Abrir en pestaña
            </Button>
            <Button
              type="button"
              onClick={download}
              disabled={!blobUrl || isLoading}
            >
              <DownloadIcon data-icon="inline-start" />
              Descargar PDF
            </Button>
          </div>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
