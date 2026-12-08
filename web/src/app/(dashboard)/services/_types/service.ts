import type { components } from "@/lib/api-types";

export type ServiceResponse = components["schemas"]["ServiceResponse"];
export type CreateServiceRequest =
  components["schemas"]["CreateServiceRequest"];
export type UpdateServiceRequest =
  components["schemas"]["UpdateServiceRequest"];

/**
 * `name` llega null cuando el servicio no tiene su fila en español en
 * i18n.entity_translations. No es un servicio sin nombre: es uno cargado por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function serviceDisplayName(
  service: Pick<ServiceResponse, "name">,
): string | null {
  const name = service.name?.trim();
  return name ? name : null;
}
