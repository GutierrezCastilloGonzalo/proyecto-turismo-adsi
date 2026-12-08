"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateCurrency() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/currencies", {
    meta: { invalidates: ["/api/currencies"] },
    onSuccess: () => {
      toast.success("Moneda creada correctamente");
      router.push("/exchange-rates/currencies");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la moneda");
    },
  });

  return {
    createCurrency: mutation.mutate,
    createCurrencyAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
