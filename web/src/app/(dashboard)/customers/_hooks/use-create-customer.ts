"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateCustomer() {
  const router = useRouter();
  const mutation = backend.useMutation("post", "/api/customers", {
    meta: { invalidates: ["/api/customers"] },
    onSuccess: () => {
      toast.success("Cliente creado correctamente");
      router.push("/customers");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el cliente");
    },
  });

  return {
    createCustomer: mutation.mutate,
    createCustomerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
