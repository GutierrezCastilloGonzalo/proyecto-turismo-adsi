"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteSupplierOptions = {
  redirectToList?: boolean;
};

export function useDeleteSupplier({
  redirectToList = false,
}: UseDeleteSupplierOptions = {}) {
  const router = useRouter();
  const mutation = backend.useMutation(
    "delete",
    "/api/suppliers/{supplierId}",
    {
      meta: { invalidates: ["/api/suppliers"] },
      onSuccess: () => {
        toast.success("Proveedor eliminado correctamente");
        if (redirectToList) router.push("/suppliers");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el proveedor");
      },
    },
  );

  return {
    deleteSupplier: mutation.mutate,
    deleteSupplierAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
