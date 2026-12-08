"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateLanguage() {
  const mutation = backend.useMutation(
    "put",
    "/api/languages/{languageId}/deactivate",
    {
      meta: {
        invalidates: ["/api/languages", "/api/languages/{languageId}"],
      },
      onSuccess: () => {
        toast.success("Idioma archivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el idioma");
      },
    },
  );

  return {
    deactivateLanguage: mutation.mutate,
    deactivateLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
