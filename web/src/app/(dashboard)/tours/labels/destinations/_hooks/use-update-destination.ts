"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateDestination() {
  const mutation = backend.useMutation(
    "put",
    "/api/destinations/{destinationId}",
    {
      meta: {
        invalidates: ["/api/destinations", "/api/destinations/{destinationId}"],
      },
      onSuccess: () => {
        toast.success("Destino actualizado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar el destino");
      },
    },
  );

  return {
    updateDestination: mutation.mutate,
    updateDestinationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
