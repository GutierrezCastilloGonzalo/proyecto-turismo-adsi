"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateDestination() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/destinations", {
    meta: { invalidates: ["/api/destinations"] },
    onSuccess: () => {
      toast.success("Destino creado correctamente");
      router.push("/tours/labels/destinations");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el destino");
    },
  });

  return {
    createDestination: mutation.mutate,
    createDestinationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
