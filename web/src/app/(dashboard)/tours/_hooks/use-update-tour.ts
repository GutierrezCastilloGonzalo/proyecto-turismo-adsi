"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useUpdateTour() {
  const mutation = backend.useMutation("put", "/api/tours/{tourId}", {
    meta: {
      invalidates: ["/api/tours", "/api/tours/{tourId}", TOUR_READINESS_PATH],
    },
    onSuccess: () => {
      toast.success("Tour actualizado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el tour");
    },
  });

  return {
    updateTour: mutation.mutate,
    updateTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
