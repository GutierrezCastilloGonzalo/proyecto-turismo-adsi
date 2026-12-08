"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useDeactivateRole() {
  const mutation = backend.useMutation(
    "put",
    "/api/roles/{roleId}/deactivate",
    {
      meta: { invalidates: ["/api/roles", "/api/roles/{roleId}"] },
      onSuccess: () => {
        toast.success("Rol archivado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo archivar el rol");
      },
    },
  );

  return {
    deactivateRole: mutation.mutate,
    deactivateRoleAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
