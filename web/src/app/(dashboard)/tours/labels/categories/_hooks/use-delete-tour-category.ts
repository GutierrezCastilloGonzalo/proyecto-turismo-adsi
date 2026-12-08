"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteTourCategoryOptions = {
  redirectToList?: boolean;
};

export function useDeleteTourCategory({
  redirectToList = false,
}: UseDeleteTourCategoryOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "delete",
    "/api/tour-categories/{tourCategoryId}",
    {
      meta: { invalidates: ["/api/tour-categories"] },
      onSuccess: () => {
        toast.success("Categoría eliminada correctamente");
        if (redirectToList) {
          router.push("/tours/labels/categories");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar la categoría");
      },
    },
  );

  return {
    deleteTourCategory: mutation.mutate,
    deleteTourCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
