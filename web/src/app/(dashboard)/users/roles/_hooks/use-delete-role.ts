"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteRoleOptions = {
  redirectToList?: boolean;
};

export function useDeleteRole({
  redirectToList = false,
}: UseDeleteRoleOptions = {}) {
  const router = useRouter();

  const mutation = backend.useMutation("delete", "/api/roles/{roleId}", {
    meta: { invalidates: ["/api/roles"] },
    onSuccess: () => {
      toast.success("Rol eliminado correctamente");
      if (redirectToList) {
        router.push("/users/roles");
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo eliminar el rol");
    },
  });

  return {
    deleteRole: mutation.mutate,
    deleteRoleAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
