"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateDestination() {
  const mutation = backend.useMutation(
    "put",
    "/api/destinations/{destinationId}/activate",
    {
      meta: {
        invalidates: ["/api/destinations", "/api/destinations/{destinationId}"],
      },
      onSuccess: () => {
        toast.success("Destino reactivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el destino");
      },
    },
  );

  return {
    activateDestination: mutation.mutate,
    activateDestinationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
