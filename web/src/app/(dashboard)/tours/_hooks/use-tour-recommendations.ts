"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useTourRecommendations(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/recommendations",
    {
      params: {
        path: { tourId },
      },
    },
    {
      enabled: Boolean(tourId) && enabled,
    },
  );
}

export function useSetTourRecommendations(_tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/recommendations",
    {
      meta: {
        invalidates: [
          "/api/tours/{tourId}/recommendations",
          TOUR_READINESS_PATH,
        ],
      },
      onSuccess: () => {
        toast.success("Recomendaciones guardadas correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudieron guardar las recomendaciones",
        );
      },
    },
  );

  return {
    setRecommendations: mutation.mutate,
    setRecommendationsAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
