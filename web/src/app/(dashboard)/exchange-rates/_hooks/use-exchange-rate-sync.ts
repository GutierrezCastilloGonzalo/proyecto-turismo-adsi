"use client";

import { toast } from "sonner";
import { BASE_PRICE_SUGGESTION_PATH } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";

export function useExchangeRateSyncStatus(
  enabled = true,
  baseCurrencyCode?: string,
  targetCurrencyCode?: string,
) {
  return backend.useQuery(
    "get",
    "/api/pricing/exchange-rates/sync/status",
    { params: { query: { baseCurrencyCode, targetCurrencyCode } } },
    { enabled },
  );
}

export function useExchangeRateSyncSource(
  baseCurrencyCode: string,
  targetCurrencyCode: string,
) {
  return backend.useQuery(
    "get",
    "/api/pricing/exchange-rates/sync/source",
    { params: { query: { baseCurrencyCode, targetCurrencyCode } } },
    { enabled: Boolean(baseCurrencyCode && targetCurrencyCode) },
  );
}

export function useExchangeRateSyncRuns(page: number, pageSize: number) {
  return backend.useQuery("get", "/api/pricing/exchange-rates/sync/runs", {
    params: { query: { Page: page, PageSize: pageSize } },
  });
}

export function useExchangeRateSyncPreview() {
  const mutation = backend.useMutation(
    "post",
    "/api/pricing/exchange-rates/sync/preview",
    {
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo previsualizar la sincronización.",
        );
      },
    },
  );

  return { preview: mutation.mutateAsync, ...mutation };
}

export function useExchangeRateSyncApply() {
  const mutation = backend.useMutation(
    "post",
    "/api/pricing/exchange-rates/sync",
    {
      meta: {
        invalidates: [
          "/api/pricing/exchange-rates",
          // Una tasa nueva o distinta cambia el precio base sugerido de los tours.
          BASE_PRICE_SUGGESTION_PATH,
          "/api/pricing/exchange-rates/sync/status",
          "/api/pricing/exchange-rates/sync/runs",
        ],
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo aplicar la sincronización.");
      },
    },
  );

  return { apply: mutation.mutateAsync, ...mutation };
}
