"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useValidateResetToken(email: string, token: string) {
  const enabled = Boolean(email && token);

  return backend.useQuery("get", "/api/auth/reset-password", {
    params: {
      query: { email, token },
    },
    enabled,
    retry: false,
  });
}

export function useResetPassword() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/auth/reset-password", {
    onSuccess: (data) => {
      toast.success(data?.message ?? "Contraseña actualizada.");
      router.replace("/login");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo restablecer la contraseña.");
    },
  });

  return {
    resetPassword: mutation.mutate,
    isPending: mutation.isPending,
  };
}
