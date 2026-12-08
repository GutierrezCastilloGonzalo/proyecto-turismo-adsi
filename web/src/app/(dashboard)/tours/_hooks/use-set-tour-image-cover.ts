"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useSetTourImageCover(_tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/images/{imageId}/cover",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/images", TOUR_READINESS_PATH],
      },
      onSuccess: () => {
        toast.success("Portada actualizada");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo cambiar la portada");
      },
    },
  );

  return {
    setCover: mutation.mutate,
    setCoverAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
