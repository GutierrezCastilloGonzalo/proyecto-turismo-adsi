"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateTour() {
  const mutation = backend.useMutation("put", "/api/tours/{tourId}/activate", {
    meta: {
      invalidates: ["/api/tours", "/api/tours/{tourId}"],
    },
    onSuccess: () => {
      toast.success("Tour reactivado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo reactivar el tour");
    },
  });

  return {
    activateTour: mutation.mutate,
    activateTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
