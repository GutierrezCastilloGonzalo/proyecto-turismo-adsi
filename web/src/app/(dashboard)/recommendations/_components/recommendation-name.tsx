"use client";

import { cn } from "@/lib/utils";

import {
  type RecommendationResponse,
  recommendationDisplayName,
} from "../_types/recommendation";

type RecommendationNameProps = {
  recommendation: Pick<RecommendationResponse, "name">;
  className?: string;
};

/**
 * Sin traducción al español no hay nombre que mostrar. Se marca como estado en vez
 * de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function RecommendationName({
  recommendation,
  className,
}: RecommendationNameProps) {
  const name = recommendationDisplayName(recommendation);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Esta recomendación no tiene nombre en español. Cárgala editándola."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
