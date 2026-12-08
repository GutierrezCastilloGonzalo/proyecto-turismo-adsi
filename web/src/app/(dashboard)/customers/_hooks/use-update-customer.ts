"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateCustomer() {
  const mutation = backend.useMutation("put", "/api/customers/{customerId}", {
    meta: {
      invalidates: ["/api/customers", "/api/customers/{customerId}"],
    },
    onSuccess: () => toast.success("Cliente actualizado correctamente"),
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el cliente");
    },
  });

  return {
    updateCustomer: mutation.mutate,
    updateCustomerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
