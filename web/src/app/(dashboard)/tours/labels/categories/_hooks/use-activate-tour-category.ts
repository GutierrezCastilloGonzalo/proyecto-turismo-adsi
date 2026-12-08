"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateTourCategory() {
  const mutation = backend.useMutation(
    "put",
    "/api/tour-categories/{tourCategoryId}/activate",
    {
      meta: {
        invalidates: [
          "/api/tour-categories",
          "/api/tour-categories/{tourCategoryId}",
        ],
      },
      onSuccess: () => {
        toast.success("Categoría reactivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar la categoría");
      },
    },
  );

  return {
    activateTourCategory: mutation.mutate,
    activateTourCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
