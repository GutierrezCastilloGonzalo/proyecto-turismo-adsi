"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useUpdateTourItinerary(
  tourId: string,
  { redirect = true }: { redirect?: boolean } = {},
) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/itineraries/{itineraryId}",
    {
      meta: {
        invalidates: [
          "/api/tours/{tourId}/itineraries",
          "/api/tours/{tourId}/itineraries/{itineraryId}",
          TOUR_READINESS_PATH,
        ],
      },
      onSuccess: () => {
        toast.success("Día actualizado correctamente");
        if (redirect) router.push(`/tours/${tourId}?tab=itinerary`);
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        // El 409 es el día repetido: lo muestra el formulario sobre el campo.
        if (err?.status === 409) return;
        toast.error(err?.message || "No se pudo actualizar el día");
      },
    },
  );

  return {
    updateItinerary: mutation.mutate,
    updateItineraryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
