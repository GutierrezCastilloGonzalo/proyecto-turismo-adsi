"use client";

import { cn } from "@/lib/utils";

import {
  type TourCategoryResponse,
  tourCategoryDisplayName,
} from "../_types/tour-category";

type TourCategoryNameProps = {
  tourCategory: Pick<TourCategoryResponse, "name">;
  className?: string;
};

/**
 * Sin traducción al español no hay nombre que mostrar. Se marca como estado en vez
 * de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function TourCategoryName({
  tourCategory,
  className,
}: TourCategoryNameProps) {
  const name = tourCategoryDisplayName(tourCategory);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Esta categoría no tiene nombre en español. Cárgala editándola."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
