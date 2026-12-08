"use client";

import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse, setCsrfToken } from "@/lib/api";
import { getSafeReturnUrl } from "@/lib/safe-return-url";

export function useLogin() {
  const router = useRouter();
  const searchParams = useSearchParams();

  const mutation = backend.useMutation("post", "/api/auth/login", {
    meta: { invalidates: ["/api/auth/me"] },
    onSuccess: (data) => {
      const csrf =
        data && typeof data === "object" && "csrfToken" in data
          ? (data as { csrfToken?: string | null }).csrfToken
          : undefined;
      setCsrfToken(csrf);

      toast.success("Sesión iniciada correctamente");
      router.replace(getSafeReturnUrl(searchParams.get("returnUrl")));
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(
        err?.message || "No se pudo iniciar sesión. Intenta de nuevo.",
      );
    },
  });

  return {
    login: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
