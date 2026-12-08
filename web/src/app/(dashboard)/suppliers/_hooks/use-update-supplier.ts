"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateSupplier() {
  const mutation = backend.useMutation("put", "/api/suppliers/{supplierId}", {
    meta: {
      invalidates: ["/api/suppliers", "/api/suppliers/{supplierId}"],
    },
    onSuccess: () => toast.success("Proveedor actualizado correctamente"),
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el proveedor");
    },
  });

  return {
    updateSupplier: mutation.mutate,
    updateSupplierAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
