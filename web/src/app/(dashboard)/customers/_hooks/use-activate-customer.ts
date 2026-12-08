"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateCustomer() {
  const mutation = backend.useMutation(
    "put",
    "/api/customers/{customerId}/activate",
    {
      meta: {
        invalidates: ["/api/customers", "/api/customers/{customerId}"],
      },
      onSuccess: () => toast.success("Cliente reactivado correctamente"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo reactivar el cliente");
      },
    },
  );

  return {
    activateCustomer: mutation.mutate,
    activateCustomerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
