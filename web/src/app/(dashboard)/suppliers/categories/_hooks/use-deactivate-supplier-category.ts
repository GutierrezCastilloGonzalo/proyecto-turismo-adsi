"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateSupplierCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/supplier-categories/{supplierCategoryId}/deactivate",
    {
      meta: {
        invalidates: [
          "/api/supplier-categories",
          "/api/supplier-categories/{supplierCategoryId}",
        ],
      },
      onSuccess: () =>
        toast.success("Categoría de proveedor archivada correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo archivar la categoría de proveedor",
        );
      },
    },
  );

  return {
    deactivateSupplierCategory: mutation.mutate,
    deactivateSupplierCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
