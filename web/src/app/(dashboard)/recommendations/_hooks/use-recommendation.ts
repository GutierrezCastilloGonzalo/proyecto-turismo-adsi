"use client";

import { backend } from "@/lib/api";

export function useRecommendation(recommendationId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/recommendations/{recommendationId}",
    { params: { path: { recommendationId } } },
    { enabled: Boolean(recommendationId) && enabled },
  );
}
