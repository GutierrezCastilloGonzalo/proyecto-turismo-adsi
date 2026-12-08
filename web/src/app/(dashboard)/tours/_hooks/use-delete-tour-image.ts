"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useDeleteTourImage(_tourId: string) {
  const mutation = backend.useMutation(
    "delete",
    "/api/tours/{tourId}/images/{imageId}",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/images", TOUR_READINESS_PATH],
      },
      onSuccess: () => {
        toast.success("Imagen eliminada");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar la imagen");
      },
    },
  );

  return {
    deleteImage: mutation.mutate,
    deleteImageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
