"use client";

import { backend } from "@/lib/api";

/** La API devuelve la galería entera y ya ordenada por (sortOrder, createdAt), sin paginar. */
export function useTourImages(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/images",
    {
      params: {
        path: { tourId },
      },
    },
    {
      enabled: Boolean(tourId) && enabled,
    },
  );
}
