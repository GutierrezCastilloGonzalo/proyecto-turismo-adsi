"use client";

import type {
  DraggableAttributes,
  DraggableSyntheticListeners,
} from "@dnd-kit/core";
import {
  CalendarDaysIcon,
  GripVerticalIcon,
  ImageOffIcon,
  PencilIcon,
  StarIcon,
  Trash2Icon,
} from "lucide-react";
import { useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { cn } from "@/lib/utils";

import {
  type TourImageResponse,
  tourImageAltText,
} from "../../_types/tour-image";

type ImageCardProps = {
  image: TourImageResponse;
  canUpdate: boolean;
  canDelete: boolean;
  onSetCover: () => void;
  onEditAlt: () => void;
  onDelete: () => void;
  dragHandle?: {
    attributes: DraggableAttributes;
    listeners: DraggableSyntheticListeners;
  };
  /** Hay un reordenamiento o un cambio de portada en curso: se evita disparar otro. */
  disabled?: boolean;
  /** Número de día de itinerario si está asignada a uno (retrocompatibilidad). */
  itineraryDayNumber?: number | null;
  /** Números de días de itinerario si está asignada a uno o varios días. */
  itineraryDayNumbers?: number[];
};

export function ImageCard({
  image,
  canUpdate,
  canDelete,
  onSetCover,
  onEditAlt,
  onDelete,
  dragHandle,
  disabled = false,
  itineraryDayNumber,
  itineraryDayNumbers,
}: ImageCardProps) {
  const alt = tourImageAltText(image);

  const resolvedDays =
    itineraryDayNumbers && itineraryDayNumbers.length > 0
      ? itineraryDayNumbers
      : itineraryDayNumber != null
        ? [itineraryDayNumber]
        : [];

  // Se guarda la URL que falló y no un booleano: si la imagen se reemplaza, la
  // nueva URL vuelve a intentarse sola, sin efecto que resetee el estado.
  const [failedUrl, setFailedUrl] = useState<string | null>(null);
  const hasFailed = failedUrl === image.url;

  return (
    <figure className="group relative overflow-hidden rounded-xl border border-brand-border bg-card">
      {/* <img> y no next/image: la URL es de un bucket externo y configurar el
          loader remoto no aporta nada a un panel de administración. */}
      {hasFailed ? (
        <div
          role="img"
          aria-label={alt ?? "Imagen que no se pudo cargar"}
          className="flex aspect-4/3 w-full flex-col items-center justify-center gap-1.5 bg-muted px-3 text-center"
        >
          <ImageOffIcon className="size-5 text-muted-foreground" />
          <p className="text-xs text-muted-foreground">
            No se pudo cargar la imagen.
          </p>
        </div>
      ) : (
        <img
          src={image.url}
          alt={alt ?? ""}
          loading="lazy"
          className="aspect-4/3 w-full object-cover"
          onError={() => setFailedUrl(image.url)}
        />
      )}

      {image.isCover ? (
        <Badge
          className="absolute left-2 top-2 z-10 gap-1 border-none bg-amber-500 font-medium text-white shadow-xs hover:bg-amber-600"
          variant="default"
        >
          <StarIcon data-icon="inline-start" className="size-3 fill-white" />
          Portada
        </Badge>
      ) : null}

      {resolvedDays.length > 0 ? (
        <Badge
          className={cn(
            "absolute top-2 z-10 font-medium",
            image.isCover ? "right-2" : "left-2",
          )}
          variant="secondary"
        >
          <CalendarDaysIcon data-icon="inline-start" className="size-3" />
          {resolvedDays.length === 1
            ? `Día ${resolvedDays[0]}`
            : `Días ${resolvedDays.join(", ")}`}
        </Badge>
      ) : null}

      <figcaption
        className={cn(
          "truncate px-3 py-2 text-xs",
          alt ? "text-foreground" : "italic text-muted-foreground",
        )}
      >
        {alt ?? "Sin texto alternativo"}
      </figcaption>

      <div className="flex items-center justify-end gap-1 border-t border-brand-border px-2 py-1">
        {dragHandle ? (
          <button
            type="button"
            className={cn(
              "mr-auto touch-none cursor-grab text-muted-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring",
              disabled && "pointer-events-none opacity-40",
            )}
            aria-label="Reordenar la imagen"
            disabled={disabled}
            {...dragHandle.attributes}
            {...dragHandle.listeners}
          >
            <GripVerticalIcon className="size-4" />
          </button>
        ) : null}
        {canUpdate && !image.isCover ? (
          <Tooltip>
            <TooltipTrigger
              render={
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  aria-label="Marcar como portada"
                  onClick={onSetCover}
                  disabled={disabled}
                  className="hover:bg-amber-50 hover:text-amber-600 dark:hover:bg-amber-950/40"
                >
                  <StarIcon className="size-4" />
                </Button>
              }
            />
            <TooltipContent side="top">Marcar como portada</TooltipContent>
          </Tooltip>
        ) : null}
        {canUpdate ? (
          <Tooltip>
            <TooltipTrigger
              render={
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  aria-label="Editar imagen"
                  onClick={onEditAlt}
                >
                  <PencilIcon className="size-4" />
                </Button>
              }
            />
            <TooltipContent side="top">Editar imagen</TooltipContent>
          </Tooltip>
        ) : null}
        {canDelete ? (
          <Tooltip>
            <TooltipTrigger
              render={
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  aria-label="Eliminar la imagen"
                  onClick={onDelete}
                  className="hover:bg-destructive/10 hover:text-destructive"
                >
                  <Trash2Icon className="size-4" />
                </Button>
              }
            />
            <TooltipContent side="top">Eliminar imagen</TooltipContent>
          </Tooltip>
        ) : null}
      </div>
    </figure>
  );
}
