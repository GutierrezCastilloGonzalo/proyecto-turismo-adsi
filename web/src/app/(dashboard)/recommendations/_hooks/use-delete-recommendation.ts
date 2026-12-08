"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteRecommendationOptions = {
  redirectToList?: boolean;
};

export function useDeleteRecommendation({
  redirectToList = false,
}: UseDeleteRecommendationOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "delete",
    "/api/recommendations/{recommendationId}",
    {
      meta: { invalidates: ["/api/recommendations"] },
      onSuccess: () => {
        toast.success("Recomendación eliminada correctamente");
        if (redirectToList) {
          router.push("/recommendations");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar la recomendación");
      },
    },
  );

  return {
    deleteRecommendation: mutation.mutate,
    deleteRecommendationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
