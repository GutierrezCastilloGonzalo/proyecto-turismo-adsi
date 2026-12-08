"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { BASE_PRICE_SUGGESTION_PATH } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";

type UseCreateExchangeRateOptions = {
  redirectToList?: boolean;
};

export function useCreateExchangeRate(
  options: UseCreateExchangeRateOptions = {},
) {
  const router = useRouter();
  const { redirectToList = true } = options;

  const mutation = backend.useMutation("post", "/api/pricing/exchange-rates", {
    meta: {
      invalidates: [
        "/api/pricing/exchange-rates",
        // Una tasa nueva o distinta cambia el precio base sugerido de los tours.
        BASE_PRICE_SUGGESTION_PATH,
        "/api/pricing/exchange-rates/latest",
      ],
    },
    onSuccess: () => {
      toast.success("Tipo de cambio registrado correctamente");
      if (redirectToList) {
        router.push("/exchange-rates");
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo registrar el tipo de cambio");
    },
  });

  return {
    createExchangeRate: mutation.mutate,
    createExchangeRateAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
