"use client";

import { ImageOffIcon, UploadIcon } from "lucide-react";
import { useRef, useState } from "react";
import { toast } from "sonner";

import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";

import { useUploadTourImage } from "../../_hooks/use-upload-tour-image";
import {
  ACCEPTED_IMAGE_TYPES_ATTRIBUTE,
  IMAGE_TYPES_CAPTION,
  MAX_IMAGES_PER_TOUR,
  validateImageFile,
} from "../../_schemas/tour-image-schema";

/** Cuántos archivos del lote ya se procesaron, contando los que se rechazaron. */
export type UploadProgress = {
  done: number;
  total: number;
};

type ImageDropzoneProps = {
  tourId: string;
  /** El tour llegó al tope de imágenes: la zona se apaga y dice por qué. */
  atLimit?: boolean;
  /** Avisa al contenedor del avance del lote para que no diga "todavía no tiene fotos". */
  onProgressChange?: (progress: UploadProgress | null) => void;
};

export function ImageDropzone({
  tourId,
  atLimit = false,
  onProgressChange,
}: ImageDropzoneProps) {
  const { uploadImageAsync } = useUploadTourImage(tourId);
  const inputRef = useRef<HTMLInputElement>(null);
  const [isOver, setIsOver] = useState(false);
  const [progress, setProgress] = useState<UploadProgress | null>(null);

  const isUploading = progress !== null;

  function report(next: UploadProgress | null) {
    setProgress(next);
    onProgressChange?.(next);
  }

  /**
   * Los archivos se suben de a uno y en serie: el endpoint recibe uno por
   * request, y en paralelo dos subidas de un tour sin portada competirían por
   * marcarla, que es exactamente lo que el índice parcial único rechaza.
   *
   * Que una subida falle no corta el lote: el toast por archivo ya lo emite
   * el onError del hook, así que acá sólo se evita que el rechazo escape del
   * for y deje los archivos siguientes sin intentar.
   *
   * El contador avanza también con los archivos que se rechazan sin salir a la
   * red: cuenta lo procesado del lote, no lo subido con éxito.
   */
  async function upload(files: FileList | null) {
    if (!files || files.length === 0) return;

    const batch = Array.from(files);
    let done = 0;
    report({ done, total: batch.length });

    for (const file of batch) {
      const error = validateImageFile(file);
      if (error) {
        toast.error(`${file.name}: ${error}`);
      } else {
        try {
          await uploadImageAsync({ file });
        } catch {
          // El toast lo emite el onError del hook; acá sólo se evita que una falla
          // corte el lote y deje los archivos siguientes sin intentar.
        }
      }

      done += 1;
      report({ done, total: batch.length });
    }

    report(null);
  }

  if (atLimit && !isUploading) {
    return (
      <div className="flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed border-brand-border p-8 text-center">
        <ImageOffIcon className="size-5 text-muted-foreground" />
        <p className="text-sm text-muted-foreground">
          Este tour llegó al tope de {MAX_IMAGES_PER_TOUR} fotos.
        </p>
        <p className="text-xs text-muted-foreground">
          Borrá alguna de las que ya están para poder subir otra.
        </p>
      </div>
    );
  }

  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed p-8 text-center transition-colors",
        isOver ? "border-primary bg-primary/5" : "border-brand-border",
        isUploading ? "pointer-events-none opacity-60" : null,
      )}
      onDragOver={(event) => {
        event.preventDefault();
        setIsOver(true);
      }}
      onDragLeave={() => setIsOver(false)}
      onDrop={(event) => {
        event.preventDefault();
        setIsOver(false);
        void upload(event.dataTransfer.files);
      }}
    >
      {isUploading ? (
        <>
          <Spinner className="size-5" />
          <p className="text-sm text-muted-foreground">
            Subiendo {Math.min(progress.done + 1, progress.total)} de{" "}
            {progress.total}…
          </p>
          <p className="text-xs text-muted-foreground">
            Las fotos aparecen en la galería a medida que terminan.
          </p>
        </>
      ) : (
        <>
          <UploadIcon className="size-5 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">
            Arrastrá las fotos acá o{" "}
            <button
              type="button"
              className="underline underline-offset-2"
              onClick={() => inputRef.current?.click()}
            >
              elegilas del equipo
            </button>
          </p>
          <p className="text-xs text-muted-foreground">{IMAGE_TYPES_CAPTION}</p>
        </>
      )}

      <input
        ref={inputRef}
        type="file"
        multiple
        accept={ACCEPTED_IMAGE_TYPES_ATTRIBUTE}
        className="sr-only"
        onChange={(event) => {
          void upload(event.target.files);
          // Sin esto, elegir el mismo archivo dos veces seguidas no dispara change.
          event.target.value = "";
        }}
      />
    </div>
  );
}
