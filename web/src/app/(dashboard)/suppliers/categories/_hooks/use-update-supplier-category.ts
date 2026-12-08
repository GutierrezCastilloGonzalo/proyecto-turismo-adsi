"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateSupplierCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/supplier-categories/{supplierCategoryId}",
    {
      meta: {
        invalidates: [
          "/api/supplier-categories",
          "/api/supplier-categories/{supplierCategoryId}",
        ],
      },
      onSuccess: () =>
        toast.success("Categoría de proveedor actualizada correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo actualizar la categoría de proveedor",
        );
      },
    },
  );

  return {
    updateSupplierCategory: mutation.mutate,
    updateSupplierCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
