"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateRole() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/roles", {
    meta: { invalidates: ["/api/roles"] },
    onSuccess: () => {
      toast.success("Rol creado correctamente");
      router.push("/users/roles");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el rol");
    },
  });

  return {
    createRole: mutation.mutate,
    createRoleAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
