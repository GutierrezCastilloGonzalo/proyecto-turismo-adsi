"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateTag() {
  const mutation = backend.useMutation("put", "/api/tags/{tagId}", {
    meta: {
      invalidates: ["/api/tags", "/api/tags/{tagId}"],
    },
    onSuccess: () => {
      toast.success("Palabra clave actualizada correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar la palabra clave");
    },
  });

  return {
    updateTag: mutation.mutate,
    updateTagAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
