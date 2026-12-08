"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

/**
 * `redirect: false` para el alta inline desde la pestaña Itinerario: el día aparece en la
 * línea de tiempo al lado, no hay a dónde ir.
 */
export function useCreateTourItinerary(
  tourId: string,
  { redirect = true }: { redirect?: boolean } = {},
) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "post",
    "/api/tours/{tourId}/itineraries",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/itineraries", TOUR_READINESS_PATH],
      },
      onSuccess: () => {
        toast.success("Día creado correctamente");
        if (redirect) router.push(`/tours/${tourId}?tab=itinerary`);
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        // El 409 es el día repetido: lo muestra el formulario sobre el campo.
        if (err?.status === 409) return;
        toast.error(err?.message || "No se pudo crear el día");
      },
    },
  );

  return {
    createItinerary: mutation.mutate,
    createItineraryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
