"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

type UseDeleteCustomerOptions = {
  redirectToList?: boolean;
};

export function useDeleteCustomer({
  redirectToList = false,
}: UseDeleteCustomerOptions = {}) {
  const router = useRouter();
  const mutation = backend.useMutation(
    "delete",
    "/api/customers/{customerId}",
    {
      meta: { invalidates: ["/api/customers"] },
      onSuccess: () => {
        toast.success("Cliente eliminado correctamente");
        if (redirectToList) router.push("/customers");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el cliente");
      },
    },
  );

  return {
    deleteCustomer: mutation.mutate,
    deleteCustomerAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
