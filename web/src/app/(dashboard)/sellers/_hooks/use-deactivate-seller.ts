"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateSeller() {
  const mutation = backend.useMutation(
    "put",
    "/api/sellers/{sellerId}/deactivate",
    {
      meta: {
        invalidates: ["/api/sellers", "/api/sellers/{sellerId}"],
      },
      onSuccess: () => toast.success("Asesor archivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el asesor");
      },
    },
  );

  return {
    deactivateSeller: mutation.mutate,
    deactivateSellerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
