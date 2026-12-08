"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateRecommendation() {
  const mutation = backend.useMutation(
    "put",
    "/api/recommendations/{recommendationId}/deactivate",
    {
      meta: {
        invalidates: [
          "/api/recommendations",
          "/api/recommendations/{recommendationId}",
        ],
      },
      onSuccess: () => {
        toast.success("Recomendación archivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar la recomendación");
      },
    },
  );

  return {
    deactivateRecommendation: mutation.mutate,
    deactivateRecommendationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
