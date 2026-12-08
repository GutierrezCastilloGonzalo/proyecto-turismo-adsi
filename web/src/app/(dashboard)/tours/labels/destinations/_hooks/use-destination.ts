"use client";

import { backend } from "@/lib/api";

export function useDestination(destinationId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/destinations/{destinationId}",
    { params: { path: { destinationId } } },
    { enabled: Boolean(destinationId) && enabled },
  );
}
