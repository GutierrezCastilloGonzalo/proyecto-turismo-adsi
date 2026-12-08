"use client";

import { toast } from "sonner";
import { SUPPLIER_RATE_PICKER_PATHS } from "@/app/(dashboard)/tours/_hooks/tour-derived-paths";
import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

export function useSupplierServices(supplierId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/suppliers/{supplierId}/services",
    { params: { path: { supplierId } } },
    { enabled: Boolean(supplierId) && enabled },
  );
}

export function useCreateSupplierService(supplierId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/suppliers/{supplierId}/services",
    {
      meta: {
        invalidates: [
          "/api/suppliers/{supplierId}/services",
          ...SUPPLIER_RATE_PICKER_PATHS,
        ],
      },
      onSuccess: () => toast.success("Tarifa de compra agregada"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo agregar la tarifa");
      },
    },
  );

  return {
    createAsync: (
      body: components["schemas"]["CreateSupplierServiceRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { supplierId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteSupplierService(supplierId: string) {
  const mutation = backend.useMutation(
    "delete",
    "/api/suppliers/{supplierId}/services/{serviceId}",
    {
      meta: {
        invalidates: [
          "/api/suppliers/{supplierId}/services",
          ...SUPPLIER_RATE_PICKER_PATHS,
        ],
      },
      onSuccess: () => toast.success("Tarifa de compra eliminada"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo quitar la tarifa");
      },
    },
  );

  return {
    deleteAsync: (serviceId: string) =>
      mutation.mutateAsync({
        params: { path: { supplierId, serviceId } },
      }),
    isPending: mutation.isPending,
  };
}
