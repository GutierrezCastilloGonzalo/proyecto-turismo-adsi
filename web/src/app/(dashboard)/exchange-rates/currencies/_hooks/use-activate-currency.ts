"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateCurrency() {
  const mutation = backend.useMutation(
    "put",
    "/api/currencies/{currencyId}/activate",
    {
      meta: {
        invalidates: ["/api/currencies", "/api/currencies/{currencyId}"],
      },
      onSuccess: () => {
        toast.success("Moneda reactivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar la moneda");
      },
    },
  );

  return {
    activateCurrency: mutation.mutate,
    activateCurrencyAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
