"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateSupplier() {
  const router = useRouter();
  const mutation = backend.useMutation("post", "/api/suppliers", {
    meta: { invalidates: ["/api/suppliers"] },
    onSuccess: () => {
      toast.success("Proveedor creado correctamente");
      router.push("/suppliers");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el proveedor");
    },
  });

  return {
    createSupplier: mutation.mutate,
    createSupplierAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
