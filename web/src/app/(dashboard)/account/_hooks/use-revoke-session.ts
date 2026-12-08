"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useRevokeSession() {
  const mutation = backend.useMutation("delete", "/api/auth/sessions/{id}", {
    meta: { invalidates: ["/api/auth/sessions"] },
    onSuccess: () => {
      toast.success("Sesión cerrada");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo cerrar la sesión");
    },
  });

  return {
    revokeSession: mutation.mutate,
    revokeSessionAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
