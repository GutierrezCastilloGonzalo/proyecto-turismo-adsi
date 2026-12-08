"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { BASE_PRICE_SUGGESTION_PATH } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteExchangeRateOptions = {
  redirectToList?: boolean;
};

export function useDeleteExchangeRate(
  options: UseDeleteExchangeRateOptions = {},
) {
  const router = useRouter();
  const { redirectToList = false } = options;

  const mutation = backend.useMutation(
    "delete",
    "/api/pricing/exchange-rates/{exchangeRateId}",
    {
      meta: {
        invalidates: [
          "/api/pricing/exchange-rates",
          // Una tasa nueva o distinta cambia el precio base sugerido de los tours.
          BASE_PRICE_SUGGESTION_PATH,
          "/api/pricing/exchange-rates/latest",
        ],
      },
      onSuccess: () => {
        toast.success("Tipo de cambio eliminado correctamente");
        if (redirectToList) {
          router.push("/exchange-rates");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el tipo de cambio");
      },
    },
  );

  return {
    deleteExchangeRate: mutation.mutate,
    deleteExchangeRateAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
