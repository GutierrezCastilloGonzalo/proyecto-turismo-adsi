"use client";

import { backend } from "@/lib/api";

/** La API devuelve los días enteros y ya ordenados por dayNumber, sin paginar. */
export function useTourItineraries(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/itineraries",
    { params: { path: { tourId } } },
    { enabled: Boolean(tourId) && enabled },
  );
}
