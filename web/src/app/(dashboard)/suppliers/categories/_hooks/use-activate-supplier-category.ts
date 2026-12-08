"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateSupplierCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/supplier-categories/{supplierCategoryId}/activate",
    {
      meta: {
        invalidates: [
          "/api/supplier-categories",
          "/api/supplier-categories/{supplierCategoryId}",
        ],
      },
      onSuccess: () =>
        toast.success("Categoría de proveedor reactivada correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo reactivar la categoría de proveedor",
        );
      },
    },
  );

  return {
    activateSupplierCategory: mutation.mutate,
    activateSupplierCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
