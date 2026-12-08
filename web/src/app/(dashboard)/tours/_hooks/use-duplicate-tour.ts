"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDuplicateTour() {
  const mutation = backend.useMutation(
    "post",
    "/api/tours/{tourId}/duplicate",
    {
      meta: {
        invalidates: ["/api/tours", "/api/tours/{tourId}"],
      },
      onSuccess: () => {
        toast.success("Tour duplicado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo duplicar el tour");
      },
    },
  );

  return {
    duplicateTour: mutation.mutate,
    duplicateTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
