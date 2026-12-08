"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useTourCategories(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/categories",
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

export function useSetTourCategories(_tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/categories",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/categories", TOUR_READINESS_PATH],
      },
      onSuccess: () => {
        toast.success("Categorías guardadas correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudieron guardar las categorías");
      },
    },
  );

  return {
    setCategories: mutation.mutate,
    setCategoriesAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
