"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteDestinationOptions = {
  redirectToList?: boolean;
};

export function useDeleteDestination({
  redirectToList = false,
}: UseDeleteDestinationOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation(
    "delete",
    "/api/destinations/{destinationId}",
    {
      meta: { invalidates: ["/api/destinations"] },
      onSuccess: () => {
        toast.success("Destino eliminado correctamente");
        if (redirectToList) {
          router.push("/tours/labels/destinations");
        }
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el destino");
      },
    },
  );

  return {
    deleteDestination: mutation.mutate,
    deleteDestinationAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
