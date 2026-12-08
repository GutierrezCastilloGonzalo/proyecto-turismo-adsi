"use client";

import { toast } from "sonner";
import { BASE_PRICE_SUGGESTION_PATH } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateExchangeRate() {
  const mutation = backend.useMutation(
    "put",
    "/api/pricing/exchange-rates/{exchangeRateId}",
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
        toast.success("Tipo de cambio actualizado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar el tipo de cambio");
      },
    },
  );

  return {
    updateExchangeRate: mutation.mutate,
    updateExchangeRateAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
