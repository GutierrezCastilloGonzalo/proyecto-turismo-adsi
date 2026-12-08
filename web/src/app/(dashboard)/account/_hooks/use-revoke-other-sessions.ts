"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useRevokeOtherSessions() {
  const mutation = backend.useMutation("delete", "/api/auth/sessions/others", {
    meta: { invalidates: ["/api/auth/sessions"] },
    onSuccess: (count) => {
      const n = typeof count === "number" ? count : Number(count ?? 0);
      toast.success(
        n > 0
          ? `Se cerraron ${n} sesión${n === 1 ? "" : "es"}`
          : "No había otras sesiones activas",
      );
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudieron cerrar las otras sesiones");
    },
  });

  return {
    revokeOtherSessions: mutation.mutate,
    revokeOtherSessionsAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
