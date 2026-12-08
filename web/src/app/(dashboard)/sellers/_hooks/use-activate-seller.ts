"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateSeller() {
  const mutation = backend.useMutation(
    "put",
    "/api/sellers/{sellerId}/activate",
    {
      meta: {
        invalidates: ["/api/sellers", "/api/sellers/{sellerId}"],
      },
      onSuccess: () => toast.success("Asesor reactivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el asesor");
      },
    },
  );

  return {
    activateSeller: mutation.mutate,
    activateSellerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
