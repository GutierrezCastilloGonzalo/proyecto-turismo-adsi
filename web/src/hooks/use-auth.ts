"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useSession(options?: { enabled?: boolean }) {
  return backend.useQuery("get", "/api/auth/me", {
    enabled: options?.enabled ?? true,
    retry: false,
    staleTime: 60_000,
  });
}

export function useLogout() {
  const queryClient = useQueryClient();
  const router = useRouter();

  return backend.useMutation("post", "/api/auth/logout", {
    onSuccess: async () => {
      queryClient.removeQueries({
        queryKey: backend.queryOptions("get", "/api/auth/me").queryKey,
      });
      toast.success("Sesión cerrada");
      router.replace("/login");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo cerrar la sesión");
    },
  });
}
