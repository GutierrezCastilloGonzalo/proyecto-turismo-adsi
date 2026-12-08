"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import {
  BASE_PRICE_SUGGESTION_PATH,
  TOUR_READINESS_PATH,
} from "./tour-derived-paths";

export function useDeleteTourItinerary(_tourId: string) {
  const mutation = backend.useMutation(
    "delete",
    "/api/tours/{tourId}/itineraries/{itineraryId}",
    {
      meta: {
        invalidates: [
          "/api/tours/{tourId}/itineraries",
          "/api/tours/{tourId}/itineraries/{itineraryId}",
          TOUR_READINESS_PATH,
          // Un día borrado se lleva sus costos: el precio sugerido cambia.
          BASE_PRICE_SUGGESTION_PATH,
        ],
      },
      onSuccess: () => {
        toast.success("Día eliminado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el día");
      },
    },
  );

  return {
    deleteItinerary: mutation.mutate,
    deleteItineraryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
