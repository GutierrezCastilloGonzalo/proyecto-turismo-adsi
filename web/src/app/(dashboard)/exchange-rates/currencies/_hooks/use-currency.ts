"use client";

import { backend } from "@/lib/api";

export function useCurrency(currencyId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/currencies/{currencyId}",
    {
      params: {
        path: { currencyId },
      },
    },
    {
      enabled: Boolean(currencyId) && enabled,
    },
  );
}
