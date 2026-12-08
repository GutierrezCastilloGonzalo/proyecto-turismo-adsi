"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateRecommendation() {
  const mutation = backend.useMutation(
    "put",
    "/api/recommendations/{recommendationId}/activate",
    {
      meta: {
        invalidates: [
          "/api/recommendations",
          "/api/recommendations/{recommendationId}",
        ],
      },
      onSuccess: () => {
        toast.success("Recomendación reactivada correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar la recomendación");
      },
    },
  );

  return {
    activateRecommendation: mutation.mutate,
    activateRecommendationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
