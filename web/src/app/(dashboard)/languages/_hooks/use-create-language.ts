"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateLanguage() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/languages", {
    meta: { invalidates: ["/api/languages"] },
    onSuccess: () => {
      toast.success("Idioma creado correctamente");
      router.push("/languages");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      const message = err?.message || "No se pudo crear el idioma";
      // El código es único incluyendo archivados: una colisión casi siempre significa que el
      // idioma existe archivado y hay que reactivarlo, no recrearlo.
      const isConflict = /ya existe/i.test(message);
      toast.error(message, {
        description: isConflict
          ? "Si no aparece en la lista, puede estar archivado: búscalo con el filtro Archivados y reactívalo en vez de crearlo de nuevo."
          : undefined,
      });
    },
  });

  return {
    createLanguage: mutation.mutate,
    createLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
