"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCreateSeller() {
  const router = useRouter();
  const mutation = backend.useMutation("post", "/api/sellers", {
    meta: { invalidates: ["/api/sellers"] },
    onSuccess: () => {
      toast.success("Asesor creado correctamente");
      router.push("/sellers");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el asesor");
    },
  });

  return {
    createSeller: mutation.mutate,
    createSellerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
