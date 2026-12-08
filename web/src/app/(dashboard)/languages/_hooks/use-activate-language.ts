"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateLanguage() {
  const mutation = backend.useMutation(
    "put",
    "/api/languages/{languageId}/activate",
    {
      meta: {
        invalidates: ["/api/languages", "/api/languages/{languageId}"],
      },
      onSuccess: () => {
        toast.success("Idioma reactivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el idioma");
      },
    },
  );

  return {
    activateLanguage: mutation.mutate,
    activateLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
