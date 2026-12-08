"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteTagOptions = {
  redirectToList?: boolean;
};

export function useDeleteTag({
  redirectToList = false,
}: UseDeleteTagOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation("delete", "/api/tags/{tagId}", {
    meta: { invalidates: ["/api/tags"] },
    onSuccess: () => {
      toast.success("Palabra clave eliminada correctamente");
      if (redirectToList) {
        router.push("/tours/labels/tags");
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo eliminar la palabra clave");
    },
  });

  return {
    deleteTag: mutation.mutate,
    deleteTagAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
