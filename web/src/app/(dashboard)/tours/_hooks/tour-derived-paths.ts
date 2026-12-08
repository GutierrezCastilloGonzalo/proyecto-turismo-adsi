/**
 * Consultas que no tienen mutación propia pero se arman a partir de otras: si quien muta la
 * fuente no las invalida, quedan cacheadas con datos viejos hasta recargar la página.
 */

/** Hoja de ruta lateral: lee itinerarios, fotos, servicios, recomendaciones y el tour. */
export const TOUR_READINESS_PATH = "/api/tours/{tourId}/booking-readiness";

/** Precio base sugerido: suma costos de itinerario convertidos con el tipo de cambio. */
export const BASE_PRICE_SUGGESTION_PATH =
  "/api/tours/{tourId}/tariff/base-price-suggestion";

/** Pickers del diálogo de costos: servicios con tarifa y proveedores por servicio. */
export const SUPPLIER_RATE_PICKER_PATHS = [
  "/api/supplier-services/services",
  "/api/services/{serviceId}/suppliers",
] as const;
