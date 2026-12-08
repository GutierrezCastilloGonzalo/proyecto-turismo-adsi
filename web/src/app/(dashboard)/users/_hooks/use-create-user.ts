"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateUser() {
  const router = useRouter();

  const mutation = backend.useMutation("post", "/api/accounts", {
    meta: { invalidates: ["/api/accounts"] },
    onSuccess: () => {
      toast.success("Usuario creado correctamente");
      router.push("/users");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el usuario");
    },
  });

  return {
    createUser: mutation.mutate,
    createUserAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
