"use client";

import { useSortable } from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";

import type { TourImageResponse } from "../../_types/tour-image";
import { ImageCard } from "./image-card";

type SortableImageCardProps = {
  image: TourImageResponse;
  canUpdate: boolean;
  canDelete: boolean;
  onSetCover: () => void;
  onEditAlt: () => void;
  onDelete: () => void;
  /** Hay un reordenamiento o un cambio de portada en curso: se evita disparar otro. */
  disabled?: boolean;
  /** Número de día de itinerario si está asignada a uno (retrocompatibilidad). */
  itineraryDayNumber?: number | null;
  /** Números de días de itinerario si está asignada a uno o varios días. */
  itineraryDayNumbers?: number[];
};

export function SortableImageCard({
  image,
  disabled = false,
  ...actions
}: SortableImageCardProps) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: image.id, disabled });

  return (
    <div
      ref={setNodeRef}
      style={{
        transform: CSS.Translate.toString(transform),
        transition,
        opacity: isDragging ? 0.5 : undefined,
      }}
    >
      <ImageCard
        image={image}
        {...actions}
        disabled={disabled}
        // El asa sólo aparece con permiso de edición: sin él no hay reordenamiento.
        dragHandle={actions.canUpdate ? { attributes, listeners } : undefined}
      />
    </div>
  );
}
