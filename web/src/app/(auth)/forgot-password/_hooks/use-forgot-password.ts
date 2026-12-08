"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useForgotPassword() {
  const mutation = backend.useMutation(
    "post",
    "/api/auth/request-password-reset",
    {
      onSuccess: (data) => {
        toast.success(
          data?.message ??
            "Si el email está registrado, recibirás instrucciones.",
        );
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo enviar el correo de recuperación.",
        );
      },
    },
  );

  return {
    requestReset: mutation.mutate,
    isPending: mutation.isPending,
    isSuccess: mutation.isSuccess,
    message: mutation.data?.message,
  };
}
