"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateCurrency() {
  const mutation = backend.useMutation("put", "/api/currencies/{currencyId}", {
    meta: {
      invalidates: ["/api/currencies", "/api/currencies/{currencyId}"],
    },
    onSuccess: () => {
      toast.success("Moneda actualizada correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar la moneda");
    },
  });

  return {
    updateCurrency: mutation.mutate,
    updateCurrencyAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
