import type { components } from "@/lib/api-types";

export type ItineraryResponse = components["schemas"]["ItineraryResponse"];
export type CreateItineraryRequest =
  components["schemas"]["CreateItineraryRequest"];
export type UpdateItineraryRequest =
  components["schemas"]["UpdateItineraryRequest"];

/**
 * `title` llega null cuando el día no tiene su fila en español en
 * i18n.entity_translations. No es un día sin título: es uno cargado por fuera de
 * la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function itineraryDisplayTitle(
  itinerary: Pick<ItineraryResponse, "title">,
): string | null {
  const title = itinerary.title?.trim();
  return title ? title : null;
}

/** dayNumber llega como number|string (int32 del OpenAPI de .NET). */
export function itineraryDayNumber(
  itinerary: Pick<ItineraryResponse, "dayNumber">,
): number {
  return Number(itinerary.dayNumber);
}
