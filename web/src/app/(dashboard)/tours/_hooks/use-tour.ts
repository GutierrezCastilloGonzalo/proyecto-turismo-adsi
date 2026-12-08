"use client";

import { backend } from "@/lib/api";

export function useTour(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}",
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
