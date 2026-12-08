"use client";

import { FileIcon, SquareArrowOutUpRightIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";

type Props = {
  document: {
    url: string;
    fileName: string;
    contentType: string | null;
  } | null;
  documentTypeLabel: string;
  onOpenChange: (open: boolean) => void;
};

/**
 * Preview dentro del admin: antes el click abría el archivo en una pestaña
 * nueva del navegador, lo que sacaba al usuario del flujo. Imagen y PDF se
 * pueden mostrar embebidos; el resto de formatos cae a un botón de descarga,
 * porque ahí sí no hay nada que renderizar en el propio dialog.
 */
export function PassengerDocumentPreviewDialog({
  document,
  documentTypeLabel,
  onOpenChange,
}: Props) {
  const isImage = document?.contentType?.startsWith("image/") ?? false;
  const isPdf = document?.contentType === "application/pdf";

  return (
    <Dialog open={document !== null} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[85vh] w-full max-w-3xl grid-rows-[auto_1fr]">
        <DialogHeader>
          <DialogTitle>{documentTypeLabel}</DialogTitle>
        </DialogHeader>

        {document ? (
          <div className="flex min-h-0 flex-1 items-center justify-center overflow-auto rounded-lg bg-muted/30">
            {isImage ? (
              // eslint-disable-next-line @next/next/no-img-element -- URL de R2 externa, no pasa por el optimizador de next/image.
              <img
                src={document.url}
                alt={document.fileName}
                className="max-h-[65vh] w-auto max-w-full object-contain"
              />
            ) : isPdf ? (
              <iframe
                src={document.url}
                title={document.fileName}
                className="h-[65vh] w-full rounded-lg border-0"
              />
            ) : (
              <div className="flex flex-col items-center gap-3 py-16 text-center">
                <FileIcon className="size-8 text-muted-foreground" />
                <p className="max-w-xs text-sm text-muted-foreground">
                  No hay vista previa para este tipo de archivo.
                </p>
              </div>
            )}
          </div>
        ) : null}

        <DialogFooter className="-mx-0 -mb-0 justify-between border-0 bg-transparent p-0 sm:justify-between">
          <p className="truncate text-xs text-muted-foreground">
            {document?.fileName}
          </p>
          <Button
            type="button"
            variant="outline"
            size="sm"
            render={
              <a href={document?.url} target="_blank" rel="noreferrer">
                <SquareArrowOutUpRightIcon className="size-4" />
                Abrir en pestaña nueva
              </a>
            }
          />
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
