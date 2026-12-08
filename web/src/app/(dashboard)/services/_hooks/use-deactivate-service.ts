"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateService() {
  const mutation = backend.useMutation(
    "put",
    "/api/services/{serviceId}/deactivate",
    {
      meta: { invalidates: ["/api/services", "/api/services/{serviceId}"] },
      onSuccess: () => {
        toast.success("Servicio archivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el servicio");
      },
    },
  );

  return {
    deactivateService: mutation.mutate,
    deactivateServiceAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
