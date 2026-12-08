"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateTourCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/tour-categories/{tourCategoryId}",
    {
      meta: {
        invalidates: [
          "/api/tour-categories",
          "/api/tour-categories/{tourCategoryId}",
        ],
      },
      onSuccess: () => {
        toast.success("Categoría actualizada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar la categoría");
      },
    },
  );

  return {
    updateTourCategory: mutation.mutate,
    updateTourCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
