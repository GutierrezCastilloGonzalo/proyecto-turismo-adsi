"use client";

import { backend } from "@/lib/api";

export function useServiceSuppliers(serviceId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/services/{serviceId}/suppliers",
    { params: { path: { serviceId } } },
    { enabled: Boolean(serviceId) && enabled },
  );
}
