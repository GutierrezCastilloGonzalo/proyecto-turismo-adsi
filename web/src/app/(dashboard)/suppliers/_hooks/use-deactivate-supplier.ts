"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateSupplier() {
  const mutation = backend.useMutation(
    "put",
    "/api/suppliers/{supplierId}/deactivate",
    {
      meta: {
        invalidates: ["/api/suppliers", "/api/suppliers/{supplierId}"],
      },
      onSuccess: () => toast.success("Proveedor archivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el proveedor");
      },
    },
  );

  return {
    deactivateSupplier: mutation.mutate,
    deactivateSupplierAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
