"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateLanguage() {
  const mutation = backend.useMutation("put", "/api/languages/{languageId}", {
    meta: {
      invalidates: ["/api/languages", "/api/languages/{languageId}"],
    },
    onSuccess: () => {
      toast.success("Idioma actualizado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el idioma");
    },
  });

  return {
    updateLanguage: mutation.mutate,
    updateLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
