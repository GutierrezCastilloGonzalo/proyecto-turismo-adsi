"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateTag() {
  const mutation = backend.useMutation("put", "/api/tags/{tagId}/activate", {
    meta: {
      invalidates: ["/api/tags", "/api/tags/{tagId}"],
    },
    onSuccess: () => {
      toast.success("Palabra clave reactivada correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo reactivar la palabra clave");
    },
  });

  return {
    activateTag: mutation.mutate,
    activateTagAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
