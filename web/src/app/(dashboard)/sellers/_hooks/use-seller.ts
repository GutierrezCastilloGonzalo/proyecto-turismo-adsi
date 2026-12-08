"use client";

import { backend } from "@/lib/api";

export function useSeller(sellerId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/sellers/{sellerId}",
    {
      params: { path: { sellerId } },
    },
    {
      enabled: Boolean(sellerId) && enabled,
    },
  );
}
