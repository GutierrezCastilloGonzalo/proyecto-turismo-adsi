"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useActivateRole() {
  const mutation = backend.useMutation("put", "/api/roles/{roleId}/activate", {
    meta: { invalidates: ["/api/roles", "/api/roles/{roleId}"] },
    onSuccess: () => {
      toast.success("Rol reactivado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo reactivar el rol");
    },
  });

  return {
    activateRole: mutation.mutate,
    activateRoleAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
