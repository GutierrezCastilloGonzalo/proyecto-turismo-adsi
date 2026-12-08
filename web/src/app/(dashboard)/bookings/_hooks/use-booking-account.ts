"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const ACCOUNT_PATH = "/api/bookings/{bookingId}/account";

/**
 * Cambiar un titular mueve el saldo de su reserva, así que también cambia lo que muestran las
 * vistas transversales: hay que invalidar las tres.
 */
const BILLING_INVALIDATES = [
  ACCOUNT_PATH,
  "/api/payments",
  "/api/receivables",
] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

/**
 * Total, asignado, cobrado, saldo, titulares y movimientos en una sola llamada: la banda los
 * muestra siempre juntos y pedirlos por separado los dejaría desincronizados entre sí.
 */
export function useBookingAccount(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    ACCOUNT_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

export function useCreatePaymentHolder(bookingId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/bookings/{bookingId}/payment-holders",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Titular agregado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo agregar el titular")),
    },
  );

  return {
    createAsync: (body: components["schemas"]["CreatePaymentHolderRequest"]) =>
      mutation.mutateAsync({ params: { path: { bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdatePaymentHolder() {
  const mutation = backend.useMutation(
    "put",
    "/api/payment-holders/{holderId}",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Titular actualizado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo actualizar el titular")),
    },
  );

  return {
    updateAsync: (
      holderId: string,
      body: components["schemas"]["UpdatePaymentHolderRequest"],
    ) => mutation.mutateAsync({ params: { path: { holderId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useTogglePaymentHolder() {
  const deactivate = backend.useMutation(
    "patch",
    "/api/payment-holders/{holderId}/deactivate",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Titular archivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo archivar el titular")),
    },
  );

  const activate = backend.useMutation(
    "patch",
    "/api/payment-holders/{holderId}/activate",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Titular reactivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo reactivar el titular")),
    },
  );

  return {
    deactivateAsync: (holderId: string) =>
      deactivate.mutateAsync({ params: { path: { holderId } } }),
    activateAsync: (holderId: string) =>
      activate.mutateAsync({ params: { path: { holderId } } }),
    isPending: deactivate.isPending || activate.isPending,
  };
}
