"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateTourCategory() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/tour-categories", {
    meta: { invalidates: ["/api/tour-categories"] },
    onSuccess: () => {
      toast.success("Categoría creada correctamente");
      router.push("/tours/labels/categories");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la categoría");
    },
  });

  return {
    createTourCategory: mutation.mutate,
    createTourCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
