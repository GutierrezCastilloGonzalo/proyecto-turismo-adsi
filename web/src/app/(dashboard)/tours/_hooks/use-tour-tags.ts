"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useTourTags(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/tags",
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

export function useSetTourTags(_tourId: string) {
  const mutation = backend.useMutation("put", "/api/tours/{tourId}/tags", {
    meta: {
      invalidates: ["/api/tours/{tourId}/tags", TOUR_READINESS_PATH],
    },
    onSuccess: () => {
      toast.success("Tags guardados correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudieron guardar los tags");
    },
  });

  return {
    setTags: mutation.mutate,
    setTagsAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
