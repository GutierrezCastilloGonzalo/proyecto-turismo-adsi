"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

export function useTourServices(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/services",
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

/**
 * El PUT reemplaza el conjunto completo y devuelve un MessageResponse, no la
 * lista: la invalidación del GET es la que trae de vuelta los nombres resueltos.
 */
export function useSetTourServices(_tourId: string) {
  const mutation = backend.useMutation("put", "/api/tours/{tourId}/services", {
    meta: {
      invalidates: ["/api/tours/{tourId}/services", TOUR_READINESS_PATH],
    },
    onSuccess: () => {
      toast.success("Servicios guardados correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudieron guardar los servicios");
    },
  });

  return {
    setServices: mutation.mutate,
    setServicesAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
