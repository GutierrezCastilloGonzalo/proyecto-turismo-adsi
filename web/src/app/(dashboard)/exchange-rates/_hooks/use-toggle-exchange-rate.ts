"use client";

import { toast } from "sonner";
import { BASE_PRICE_SUGGESTION_PATH } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateExchangeRate(onSuccessCallback?: () => void) {
  const mutation = backend.useMutation(
    "put",
    "/api/pricing/exchange-rates/{exchangeRateId}/activate",
    {
      meta: {
        invalidates: [
          "/api/pricing/exchange-rates",
          // Una tasa nueva o distinta cambia el precio base sugerido de los tours.
          BASE_PRICE_SUGGESTION_PATH,
          "/api/pricing/exchange-rates/latest",
          "/api/pricing/exchange-rates/{exchangeRateId}",
        ],
      },
      onSuccess: () => {
        toast.success("Tipo de cambio reactivado correctamente");
        onSuccessCallback?.();
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el tipo de cambio");
      },
    },
  );

  return {
    activateExchangeRate: mutation.mutate,
    activateExchangeRateAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}

export function useDeactivateExchangeRate(onSuccessCallback?: () => void) {
  const mutation = backend.useMutation(
    "put",
    "/api/pricing/exchange-rates/{exchangeRateId}/deactivate",
    {
      meta: {
        invalidates: [
          "/api/pricing/exchange-rates",
          // Una tasa nueva o distinta cambia el precio base sugerido de los tours.
          BASE_PRICE_SUGGESTION_PATH,
          "/api/pricing/exchange-rates/latest",
          "/api/pricing/exchange-rates/{exchangeRateId}",
        ],
      },
      onSuccess: () => {
        toast.success("Tipo de cambio desactivado correctamente");
        onSuccessCallback?.();
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo desactivar el tipo de cambio");
      },
    },
  );

  return {
    deactivateExchangeRate: mutation.mutate,
    deactivateExchangeRateAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
