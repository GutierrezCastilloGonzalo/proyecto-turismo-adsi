"use client";

import { backend } from "@/lib/api";

export function useTourCategory(tourCategoryId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tour-categories/{tourCategoryId}",
    { params: { path: { tourCategoryId } } },
    { enabled: Boolean(tourCategoryId) && enabled },
  );
}
