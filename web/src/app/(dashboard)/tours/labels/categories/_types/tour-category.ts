import type { components } from "@/lib/api-types";

export type TourCategoryResponse =
  components["schemas"]["TourCategoryResponse"];
export type CreateTourCategoryRequest =
  components["schemas"]["CreateTourCategoryRequest"];
export type UpdateTourCategoryRequest =
  components["schemas"]["UpdateTourCategoryRequest"];

/**
 * `name` llega null cuando la categoría no tiene su fila en español en
 * i18n.entity_translations. No es una categoría sin nombre: es una cargada por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function tourCategoryDisplayName(
  tourCategory: Pick<TourCategoryResponse, "name">,
): string | null {
  const name = tourCategory.name?.trim();
  return name ? name : null;
}
