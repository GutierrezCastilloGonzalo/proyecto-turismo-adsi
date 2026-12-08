import type { components } from "@/lib/api-types";

export type TagResponse = components["schemas"]["TagResponse"];
export type CreateTagRequest = components["schemas"]["CreateTagRequest"];
export type UpdateTagRequest = components["schemas"]["UpdateTagRequest"];

/**
 * `name` llega null cuando el tag no tiene su fila en español en
 * i18n.entity_translations. No es un tag sin nombre: es uno cargado por fuera
 * de la aplicación. Se muestra como estado, nunca como cadena vacía.
 */
export function tagDisplayName(tag: Pick<TagResponse, "name">): string | null {
  const name = tag.name?.trim();
  return name ? name : null;
}
