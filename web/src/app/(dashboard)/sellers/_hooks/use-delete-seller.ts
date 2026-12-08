"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteSellerOptions = {
  redirectToList?: boolean;
};

export function useDeleteSeller({
  redirectToList = false,
}: UseDeleteSellerOptions = {}) {
  const router = useRouter();
  const mutation = backend.useMutation("delete", "/api/sellers/{sellerId}", {
    meta: { invalidates: ["/api/sellers"] },
    onSuccess: () => {
      toast.success("Asesor eliminado correctamente");
      if (redirectToList) router.push("/sellers");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo eliminar el asesor");
    },
  });

  return {
    deleteSeller: mutation.mutate,
    deleteSellerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
