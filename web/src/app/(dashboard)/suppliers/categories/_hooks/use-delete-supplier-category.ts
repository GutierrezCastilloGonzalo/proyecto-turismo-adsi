"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteSupplierCategoryOptions = {
  redirectToList?: boolean;
};

export function useDeleteSupplierCategory({
  redirectToList = false,
}: UseDeleteSupplierCategoryOptions = {}) {
  const router = useRouter();
  const mutation = backend.useMutation(
    "delete",
    "/api/supplier-categories/{supplierCategoryId}",
    {
      meta: { invalidates: ["/api/supplier-categories"] },
      onSuccess: () => {
        toast.success("Categoría de proveedor eliminada correctamente");
        if (redirectToList) router.push("/suppliers/categories");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo eliminar la categoría de proveedor",
        );
      },
    },
  );

  return {
    deleteSupplierCategory: mutation.mutate,
    deleteSupplierCategoryAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
