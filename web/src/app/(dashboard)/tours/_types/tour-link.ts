import type { components } from "@/lib/api-types";

export type TourServiceResponse = components["schemas"]["TourServiceResponse"];
export type TourRecommendationResponse =
  components["schemas"]["TourRecommendationResponse"];
export type TourCategoryLinkResponse =
  components["schemas"]["TourCategoryLinkResponse"];
export type TourDestinationResponse =
  components["schemas"]["TourDestinationResponse"];
export type TourTagResponse = components["schemas"]["TourTagResponse"];
export type SetTourServicesRequest =
  components["schemas"]["SetTourServicesRequest"];
export type SetTourRecommendationsRequest =
  components["schemas"]["SetTourRecommendationsRequest"];
export type SetTourCategoriesRequest =
  components["schemas"]["SetTourCategoriesRequest"];
export type SetTourDestinationsRequest =
  components["schemas"]["SetTourDestinationsRequest"];
export type SetTourTagsRequest = components["schemas"]["SetTourTagsRequest"];

/** Lo mínimo que una columna del picker necesita mostrar de un elemento. */
export type PickerItem = {
  id: string;
  name: string | null;
};

/**
 * `name` llega null cuando el servicio o la recomendación no tiene su fila en
 * español en i18n.entity_translations. Se muestra como estado, nunca como cadena
 * vacía, y el elemento sigue siendo seleccionable.
 */
export function pickerDisplayName(
  item: Pick<PickerItem, "name">,
): string | null {
  const name = item.name?.trim();
  return name ? name : null;
}
