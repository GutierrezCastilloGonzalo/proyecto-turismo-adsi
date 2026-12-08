"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteCurrencyOptions = {
  redirectToList?: boolean;
};

export function useDeleteCurrency({
  redirectToList = false,
}: UseDeleteCurrencyOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "delete",
    "/api/currencies/{currencyId}",
    {
      meta: { invalidates: ["/api/currencies"] },
      onSuccess: () => {
        toast.success("Moneda eliminada correctamente");
        if (redirectToList) {
          router.push("/exchange-rates/currencies");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar la moneda");
      },
    },
  );

  return {
    deleteCurrency: mutation.mutate,
    deleteCurrencyAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
