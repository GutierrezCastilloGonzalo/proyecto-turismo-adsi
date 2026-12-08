"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateService() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/services", {
    meta: { invalidates: ["/api/services"] },
    onSuccess: () => {
      toast.success("Servicio creado correctamente");
      router.push("/services");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el servicio");
    },
  });

  return {
    createService: mutation.mutate,
    createServiceAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
