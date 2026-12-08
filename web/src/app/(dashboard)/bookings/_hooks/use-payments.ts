"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

/**
 * Un movimiento se ve en tres lugares: el estado de cuenta de su reserva, la bandeja transversal
 * y las cuentas por cobrar. Los tres tienen que refrescarse — invalidar sólo el primero dejaba la
 * bandeja mostrando filas ya aprobadas, con sus acciones todavía visibles.
 */
const BILLING_INVALIDATES = [
  "/api/bookings/{bookingId}/account",
  "/api/payments",
  "/api/receivables",
] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useRegisterPayment(holderId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/payment-holders/{holderId}/payments",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Abono registrado, queda en verificación"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo registrar el abono")),
    },
  );

  return {
    registerAsync: (body: components["schemas"]["RegisterPaymentRequest"]) =>
      mutation.mutateAsync({ params: { path: { holderId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdatePayment() {
  const mutation = backend.useMutation("put", "/api/payments/{paymentId}", {
    meta: { invalidates: BILLING_INVALIDATES },
    onSuccess: () => toast.success("Abono actualizado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo actualizar el abono")),
  });

  return {
    updateAsync: (
      paymentId: string,
      body: components["schemas"]["UpdatePaymentRequest"],
    ) => mutation.mutateAsync({ params: { path: { paymentId } }, body }),
    isPending: mutation.isPending,
  };
}

/** Aprobar y rechazar comparten permiso (`Payment:ChangeStatus`) y invalidación. */
export function useReviewPayment() {
  const approve = backend.useMutation(
    "patch",
    "/api/payments/{paymentId}/approve",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Abono aprobado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo aprobar el abono")),
    },
  );

  const reject = backend.useMutation(
    "patch",
    "/api/payments/{paymentId}/reject",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Abono rechazado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo rechazar el abono")),
    },
  );

  return {
    approveAsync: (paymentId: string) =>
      approve.mutateAsync({ params: { path: { paymentId } } }),
    rejectAsync: (paymentId: string) =>
      reject.mutateAsync({ params: { path: { paymentId } } }),
    isPending: approve.isPending || reject.isPending,
  };
}

export function useRefundPayment() {
  const mutation = backend.useMutation(
    "post",
    "/api/payments/{paymentId}/refund",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () =>
        toast.success("Devolución registrada, queda en verificación"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo registrar la devolución")),
    },
  );

  return {
    refundAsync: (
      paymentId: string,
      body: components["schemas"]["RefundPaymentRequest"],
    ) => mutation.mutateAsync({ params: { path: { paymentId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useTogglePayment() {
  const deactivate = backend.useMutation(
    "patch",
    "/api/payments/{paymentId}/deactivate",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Movimiento archivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo archivar el movimiento")),
    },
  );

  const activate = backend.useMutation(
    "patch",
    "/api/payments/{paymentId}/activate",
    {
      meta: { invalidates: BILLING_INVALIDATES },
      onSuccess: () => toast.success("Movimiento reactivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo reactivar el movimiento")),
    },
  );

  return {
    deactivateAsync: (paymentId: string) =>
      deactivate.mutateAsync({ params: { path: { paymentId } } }),
    activateAsync: (paymentId: string) =>
      activate.mutateAsync({ params: { path: { paymentId } } }),
    isPending: deactivate.isPending || activate.isPending,
  };
}
