"use client";

import { backend } from "@/lib/api";

/**
 * Resumen agregado (conteos y nombres, no listas completas) para la hoja de ruta lateral —
 * reemplaza los fetches completos de itinerarios/imágenes/servicios/recomendaciones que antes se
 * disparaban sólo para armar 4-5 líneas de resumen. Cada pestaña sigue pidiendo su propio detalle
 * completo con sus hooks de siempre cuando el usuario entra a ella.
 */
export function useTourBookingReadiness(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/booking-readiness",
    { params: { path: { tourId } } },
    { enabled: Boolean(tourId) && enabled },
  );
}
