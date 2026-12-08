"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteLanguageOptions = {
  redirectToList?: boolean;
};

export function useDeleteLanguage({
  redirectToList = false,
}: UseDeleteLanguageOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "delete",
    "/api/languages/{languageId}",
    {
      meta: { invalidates: ["/api/languages"] },
      onSuccess: () => {
        toast.success("Idioma eliminado correctamente");
        if (redirectToList) {
          router.push("/languages");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el idioma");
      },
    },
  );

  return {
    deleteLanguage: mutation.mutate,
    deleteLanguageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
