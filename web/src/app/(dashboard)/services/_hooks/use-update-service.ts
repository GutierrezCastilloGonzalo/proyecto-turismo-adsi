"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateService() {
  const mutation = backend.useMutation("put", "/api/services/{serviceId}", {
    meta: { invalidates: ["/api/services", "/api/services/{serviceId}"] },
    onSuccess: () => {
      toast.success("Servicio actualizado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el servicio");
    },
  });

  return {
    updateService: mutation.mutate,
    updateServiceAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
