import type { components } from "@/lib/api-types";

export type DestinationResponse = components["schemas"]["DestinationResponse"];
export type CreateDestinationRequest =
  components["schemas"]["CreateDestinationRequest"];
export type UpdateDestinationRequest =
  components["schemas"]["UpdateDestinationRequest"];

/**
 * `name` llega null cuando el destino no tiene su fila en español en
 * i18n.entity_translations. No es un destino sin nombre: es uno cargado por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function destinationDisplayName(
  destination: Pick<DestinationResponse, "name">,
): string | null {
  const name = destination.name?.trim();
  return name ? name : null;
}
