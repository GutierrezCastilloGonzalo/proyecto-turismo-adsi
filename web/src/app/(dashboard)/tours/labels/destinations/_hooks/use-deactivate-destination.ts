"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateDestination() {
  const mutation = backend.useMutation(
    "put",
    "/api/destinations/{destinationId}/deactivate",
    {
      meta: {
        invalidates: ["/api/destinations", "/api/destinations/{destinationId}"],
      },
      onSuccess: () => {
        toast.success("Destino archivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el destino");
      },
    },
  );

  return {
    deactivateDestination: mutation.mutate,
    deactivateDestinationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
