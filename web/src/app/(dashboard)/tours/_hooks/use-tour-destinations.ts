"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useTourDestinations(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/destinations",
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

export function useSetTourDestinations(_tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/destinations",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/destinations", TOUR_READINESS_PATH],
      },
      onSuccess: () => {
        toast.success("Destinos guardados correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudieron guardar los destinos");
      },
    },
  );

  return {
    setDestinations: mutation.mutate,
    setDestinationsAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
