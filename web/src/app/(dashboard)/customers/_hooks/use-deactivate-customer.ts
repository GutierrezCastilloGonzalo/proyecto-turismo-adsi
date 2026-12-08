"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateCustomer() {
  const mutation = backend.useMutation(
    "put",
    "/api/customers/{customerId}/deactivate",
    {
      meta: {
        invalidates: ["/api/customers", "/api/customers/{customerId}"],
      },
      onSuccess: () => toast.success("Cliente archivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el cliente");
      },
    },
  );

  return {
    deactivateCustomer: mutation.mutate,
    deactivateCustomerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
