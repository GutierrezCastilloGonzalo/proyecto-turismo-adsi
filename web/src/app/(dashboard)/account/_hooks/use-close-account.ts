"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCloseAccount() {
  const queryClient = useQueryClient();
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/auth/close-account", {
    onSuccess: async (data) => {
      queryClient.removeQueries({
        queryKey: backend.queryOptions("get", "/api/auth/me").queryKey,
      });
      toast.success(data?.message || "Cuenta cerrada");
      router.replace("/login");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo cerrar la cuenta");
    },
  });

  return {
    closeAccount: mutation.mutate,
    closeAccountAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
