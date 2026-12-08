import type { components } from "@/lib/api-types";

export type TourResponse = components["schemas"]["TourResponse"];
export type CreateTourRequest = components["schemas"]["CreateTourRequest"];
export type UpdateTourRequest = components["schemas"]["UpdateTourRequest"];
export type DuplicateTourRequest =
  components["schemas"]["DuplicateTourRequest"];

/**
 * `name` llega null cuando el tour no tiene su fila en español en
 * i18n.entity_translations. No es un tour sin nombre: es un tour cargado por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function tourDisplayName(
  tour: Pick<TourResponse, "name">,
): string | null {
  const name = tour.name?.trim();
  return name ? name : null;
}

/** days/nights llegan como number|string (int32 del OpenAPI de .NET). */
export function tourDuration(
  tour: Pick<TourResponse, "days" | "nights">,
): string {
  const days = Number(tour.days);
  const nights = Number(tour.nights);
  const dayLabel = days === 1 ? "día" : "días";
  const nightLabel = nights === 1 ? "noche" : "noches";
  return `${days} ${dayLabel} / ${nights} ${nightLabel}`;
}
