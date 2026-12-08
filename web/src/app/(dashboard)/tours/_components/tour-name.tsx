"use client";

import { cn } from "@/lib/utils";

import { type TourResponse, tourDisplayName } from "../_types/tour";

type TourNameProps = {
  tour: Pick<TourResponse, "name">;
  className?: string;
};

/**
 * Un tour sin traducción al español no tiene nombre que mostrar. Se marca como
 * estado en vez de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function TourName({ tour, className }: TourNameProps) {
  const name = tourDisplayName(tour);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Este tour no tiene nombre en español. Cárgalo editándolo."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
