"use client";

import { backend } from "@/lib/api";

/**
 * Lecturas del catálogo global de ejes. Viven acá y no en `_hooks/` de la
 * feature porque las consumen dos pantallas distintas: la administración del
 * catálogo y la configuración del tarifario de cada tour.
 */

/** El backend devuelve todos los ejes de una: no hay paginación que manejar. */
export function useVariantAttributesCatalog(enabled = true) {
  return backend.useQuery("get", "/api/variant-attributes", {}, { enabled });
}

export function useVariantAttributeValuesCatalog(
  attributeId: string | null,
  enabled = true,
) {
  return backend.useQuery(
    "get",
    "/api/variant-attributes/{attributeId}/values",
    { params: { path: { attributeId: attributeId ?? "" } } },
    { enabled: Boolean(attributeId) && enabled },
  );
}
