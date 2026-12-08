"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateRecommendation() {
  const mutation = backend.useMutation(
    "put",
    "/api/recommendations/{recommendationId}",
    {
      meta: {
        invalidates: [
          "/api/recommendations",
          "/api/recommendations/{recommendationId}",
        ],
      },
      onSuccess: () => {
        toast.success("Recomendación actualizada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar la recomendación");
      },
    },
  );

  return {
    updateRecommendation: mutation.mutate,
    updateRecommendationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
