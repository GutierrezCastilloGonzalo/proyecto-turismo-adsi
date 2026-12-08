"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateCurrency() {
  const mutation = backend.useMutation(
    "put",
    "/api/currencies/{currencyId}/deactivate",
    {
      meta: {
        invalidates: ["/api/currencies", "/api/currencies/{currencyId}"],
      },
      onSuccess: () => {
        toast.success("Moneda archivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar la moneda");
      },
    },
  );

  return {
    deactivateCurrency: mutation.mutate,
    deactivateCurrencyAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
