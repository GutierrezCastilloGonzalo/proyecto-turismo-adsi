"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateTour() {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/deactivate",
    {
      meta: {
        invalidates: ["/api/tours", "/api/tours/{tourId}"],
      },
      onSuccess: () => {
        toast.success("Tour archivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el tour");
      },
    },
  );

  return {
    deactivateTour: mutation.mutate,
    deactivateTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
