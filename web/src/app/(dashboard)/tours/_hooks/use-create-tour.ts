"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateTour() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/tours", {
    meta: { invalidates: ["/api/tours"] },
    onSuccess: () => {
      toast.success("Tour creado correctamente");
      router.push("/tours");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el tour");
    },
  });

  return {
    createTour: mutation.mutate,
    createTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
