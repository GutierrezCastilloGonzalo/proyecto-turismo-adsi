"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useChangePassword() {
  const mutation = backend.useMutation("post", "/api/auth/change-password", {
    meta: { invalidates: ["/api/auth/me", "/api/auth/sessions"] },
    onSuccess: (data) => {
      toast.success(data?.message || "Contraseña actualizada correctamente");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo cambiar la contraseña");
    },
  });

  return {
    changePassword: mutation.mutate,
    changePasswordAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
