"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateUser() {
  const mutation = backend.useMutation(
    "put",
    "/api/accounts/{accountId}/deactivate",
    {
      meta: { invalidates: ["/api/accounts", "/api/accounts/{accountId}"] },
      onSuccess: (data) => {
        toast.success(data?.message || "Usuario desactivado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo desactivar el usuario");
      },
    },
  );

  return {
    deactivateUser: mutation.mutate,
    deactivateUserAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
