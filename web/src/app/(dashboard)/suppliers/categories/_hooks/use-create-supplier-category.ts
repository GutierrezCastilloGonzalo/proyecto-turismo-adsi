"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateSupplierCategory() {
  const router = useRouter();
  const mutation = backend.useMutation("post", "/api/supplier-categories", {
    meta: { invalidates: ["/api/supplier-categories"] },
    onSuccess: () => {
      toast.success("Categoría de proveedor creada correctamente");
      router.push("/suppliers/categories");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la categoría de proveedor");
    },
  });

  return {
    createSupplierCategory: mutation.mutate,
    createSupplierCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
