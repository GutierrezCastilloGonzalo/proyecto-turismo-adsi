"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateRecommendation() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/recommendations", {
    meta: { invalidates: ["/api/recommendations"] },
    onSuccess: () => {
      toast.success("Recomendación creada correctamente");
      router.push("/recommendations");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la recomendación");
    },
  });

  return {
    createRecommendation: mutation.mutate,
    createRecommendationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
