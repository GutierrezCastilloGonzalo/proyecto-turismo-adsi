"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateTourImageAlt(_tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/images/{imageId}",
    {
      meta: { invalidates: ["/api/tours/{tourId}/images"] },
      onSuccess: () => {
        toast.success("Texto alternativo guardado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo guardar el texto alternativo");
      },
    },
  );

  return {
    updateAltText: mutation.mutate,
    updateAltTextAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
