"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteTourOptions = {
  redirectToList?: boolean;
};

export function useDeleteTour({
  redirectToList = false,
}: UseDeleteTourOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation("delete", "/api/tours/{tourId}", {
    meta: { invalidates: ["/api/tours"] },
    onSuccess: () => {
      toast.success("Tour eliminado correctamente");
      if (redirectToList) {
        router.push("/tours");
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo eliminar el tour");
    },
  });

  return {
    deleteTour: mutation.mutate,
    deleteTourAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
