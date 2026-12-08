"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateService() {
  const mutation = backend.useMutation(
    "put",
    "/api/services/{serviceId}/activate",
    {
      meta: { invalidates: ["/api/services", "/api/services/{serviceId}"] },
      onSuccess: () => {
        toast.success("Servicio reactivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el servicio");
      },
    },
  );

  return {
    activateService: mutation.mutate,
    activateServiceAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
