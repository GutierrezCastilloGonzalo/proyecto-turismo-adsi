"use client";

import { backend } from "@/lib/api";

export function useCustomer(customerId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/customers/{customerId}",
    {
      params: { path: { customerId } },
    },
    {
      enabled: Boolean(customerId) && enabled,
    },
  );
}
