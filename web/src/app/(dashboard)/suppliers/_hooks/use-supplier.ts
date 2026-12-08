"use client";

import { backend } from "@/lib/api";

export function useSupplier(supplierId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/suppliers/{supplierId}",
    {
      params: { path: { supplierId } },
    },
    {
      enabled: Boolean(supplierId) && enabled,
    },
  );
}
