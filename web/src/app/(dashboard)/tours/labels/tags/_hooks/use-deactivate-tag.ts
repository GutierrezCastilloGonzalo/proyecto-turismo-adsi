"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateTag() {
  const mutation = backend.useMutation("put", "/api/tags/{tagId}/deactivate", {
    meta: {
      invalidates: ["/api/tags", "/api/tags/{tagId}"],
    },
    onSuccess: () => {
      toast.success("Palabra clave archivada correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo archivar la palabra clave");
    },
  });

  return {
    deactivateTag: mutation.mutate,
    deactivateTagAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
