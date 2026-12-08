"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateTourCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/tour-categories/{tourCategoryId}/deactivate",
    {
      meta: {
        invalidates: [
          "/api/tour-categories",
          "/api/tour-categories/{tourCategoryId}",
        ],
      },
      onSuccess: () => {
        toast.success("Categoría archivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar la categoría");
      },
    },
  );

  return {
    deactivateTourCategory: mutation.mutate,
    deactivateTourCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
