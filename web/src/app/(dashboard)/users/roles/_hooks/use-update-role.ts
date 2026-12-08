"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useUpdateRole() {
  const mutation = backend.useMutation("put", "/api/roles/{roleId}", {
    meta: { invalidates: ["/api/roles", "/api/roles/{roleId}"] },
    onSuccess: () => {
      toast.success("Rol actualizado correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar el rol");
    },
  });

  return {
    updateRole: mutation.mutate,
    updateRoleAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
