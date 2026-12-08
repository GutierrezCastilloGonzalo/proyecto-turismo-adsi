"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateSupplier() {
  const mutation = backend.useMutation(
    "put",
    "/api/suppliers/{supplierId}/activate",
    {
      meta: {
        invalidates: ["/api/suppliers", "/api/suppliers/{supplierId}"],
      },
      onSuccess: () => toast.success("Proveedor reactivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el proveedor");
      },
    },
  );

  return {
    activateSupplier: mutation.mutate,
    activateSupplierAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
