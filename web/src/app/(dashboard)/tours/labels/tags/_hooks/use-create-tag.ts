"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateTag() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/tags", {
    meta: { invalidates: ["/api/tags"] },
    onSuccess: () => {
      toast.success("Palabra clave creada correctamente");
      router.push("/tours/labels/tags");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la palabra clave");
    },
  });

  return {
    createTag: mutation.mutate,
    createTagAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
