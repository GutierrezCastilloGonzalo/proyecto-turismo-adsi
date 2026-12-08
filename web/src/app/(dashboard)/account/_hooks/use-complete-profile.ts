"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCompleteProfile() {
  const mutation = backend.useMutation("put", "/api/auth/profile", {
    meta: { invalidates: ["/api/auth/me"] },
    onSuccess: () => {
      toast.success("Perfil actualizado");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo guardar el perfil");
    },
  });

  return {
    completeProfile: mutation.mutate,
    isPending: mutation.isPending,
  };
}
