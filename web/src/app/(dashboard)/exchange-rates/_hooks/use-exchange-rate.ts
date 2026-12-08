"use client";

import { backend } from "@/lib/api";

export function useExchangeRate(exchangeRateId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/pricing/exchange-rates/{exchangeRateId}",
    {
      params: { path: { exchangeRateId } },
    },
    {
      enabled: Boolean(exchangeRateId) && enabled,
    },
  );
}
