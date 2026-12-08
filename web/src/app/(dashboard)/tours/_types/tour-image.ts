import type { components } from "@/lib/api-types";

export type TourImageResponse = components["schemas"]["TourImageResponse"];
export type UpdateTourImageAltTextRequest =
  components["schemas"]["UpdateTourImageAltTextRequest"];
export type AssignTourImageItineraryRequest =
  components["schemas"]["AssignTourImageItineraryRequest"];
export type AssignTourImageItineraryPayload =
  | string
  | null
  | string[]
  | {
      itineraryId?: string | null;
      itineraryIds?: string[];
    };
export type ReorderTourImagesRequest =
  components["schemas"]["ReorderTourImagesRequest"];

/**
 * Devuelve la lista de IDs de itinerario a los que está asociada una imagen.
 * Soporta de manera transparente tanto el nuevo array `itineraryIds` como el
 * campo histórico retrocompatible `itineraryId`.
 */
export function getImageItineraryIds(
  image?: Pick<TourImageResponse, "itineraryId" | "itineraryIds"> | null,
): string[] {
  if (!image) return [];
  if (Array.isArray(image.itineraryIds) && image.itineraryIds.length > 0) {
    return image.itineraryIds;
  }
  if (image.itineraryId) {
    return [image.itineraryId];
  }
  return [];
}

/**
 * `altText` llega null cuando la imagen no tiene su fila en español en
 * i18n.entity_translations. No es una imagen con alt vacío: es una sin alt
 * cargado. Se muestra como estado, nunca como cadena vacía.
 */
export function tourImageAltText(
  image: Pick<TourImageResponse, "altText">,
): string | null {
  const alt = image.altText?.trim();
  return alt ? alt : null;
}

/** sortOrder llega como number|string (int32 del OpenAPI de .NET). */
export function tourImageSortOrder(
  image: Pick<TourImageResponse, "sortOrder">,
): number {
  return Number(image.sortOrder);
}
