"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useSetDefaultLanguage() {
  const mutation = backend.useMutation(
    "put",
    "/api/languages/{languageId}/set-default",
    {
      // El swap toca dos filas: la que toma la marca y la que la suelta.
      meta: {
        invalidates: ["/api/languages", "/api/languages/{languageId}"],
      },
      onSuccess: () => {
        toast.success("Idioma predeterminado actualizado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo definir el idioma predeterminado",
        );
      },
    },
  );

  return {
    setDefaultLanguage: mutation.mutate,
    setDefaultLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
