import type { components } from "@/lib/api-types";

export type RecommendationResponse =
  components["schemas"]["RecommendationResponse"];
export type CreateRecommendationRequest =
  components["schemas"]["CreateRecommendationRequest"];
export type UpdateRecommendationRequest =
  components["schemas"]["UpdateRecommendationRequest"];

/**
 * `name` llega null cuando la recomendación no tiene su fila en español en
 * i18n.entity_translations. No es un recomendación sin nombre: es uno cargado por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function recommendationDisplayName(
  recommendation: Pick<RecommendationResponse, "name">,
): string | null {
  const name = recommendation.name?.trim();
  return name ? name : null;
}
