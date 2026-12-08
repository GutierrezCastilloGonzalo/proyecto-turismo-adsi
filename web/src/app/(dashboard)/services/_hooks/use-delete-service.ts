"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteServiceOptions = {
  redirectToList?: boolean;
};

export function useDeleteService({
  redirectToList = false,
}: UseDeleteServiceOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation("delete", "/api/services/{serviceId}", {
    meta: { invalidates: ["/api/services"] },
    onSuccess: () => {
      toast.success("Servicio eliminado correctamente");
      if (redirectToList) {
        router.push("/services");
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo eliminar el servicio");
    },
  });

  return {
    deleteService: mutation.mutate,
    deleteServiceAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
