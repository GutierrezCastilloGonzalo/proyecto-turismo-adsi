"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateSeller() {
  const mutation = backend.useMutation("put", "/api/sellers/{sellerId}", {
    meta: {
      invalidates: ["/api/sellers", "/api/sellers/{sellerId}"],
    },
    onSuccess: () => toast.success("Asesor actualizado correctamente"),
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el asesor");
    },
  });

  return {
    updateSeller: mutation.mutate,
    updateSellerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
