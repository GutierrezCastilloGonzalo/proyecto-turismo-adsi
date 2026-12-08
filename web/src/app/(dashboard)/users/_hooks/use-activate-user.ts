"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateUser() {
  const mutation = backend.useMutation(
    "put",
    "/api/accounts/{accountId}/activate",
    {
      meta: { invalidates: ["/api/accounts", "/api/accounts/{accountId}"] },
      onSuccess: (data) => {
        toast.success(data?.message || "Usuario activado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo activar el usuario");
      },
    },
  );

  return {
    activateUser: mutation.mutate,
    activateUserAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
