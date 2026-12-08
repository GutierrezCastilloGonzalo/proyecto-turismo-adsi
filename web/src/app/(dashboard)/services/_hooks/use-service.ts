"use client";

import { backend } from "@/lib/api";

export function useService(serviceId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/services/{serviceId}",
    { params: { path: { serviceId } } },
    { enabled: Boolean(serviceId) && enabled },
  );
}
