"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { backend, fetchClient, getErrorMessage } from "@/lib/api";
import type { components } from "@/lib/api-types";

import {
  PURCHASE_ORDER_INVALIDATES,
  type SupplierPaymentResponse,
} from "./use-purchase-order";

/**
 * Registrar y anular devuelven la orden con el saldo nuevo; igual se invalida
 * todo lo que la muestra (detalle, lista de la reserva, cuentas por pagar).
 */
export function useSupplierPayments(orderId: string) {
  const register = backend.useMutation(
    "post",
    "/api/purchase-orders/{id}/payments",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: () => toast.success("Pago registrado"),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo registrar el pago")),
    },
  );
  const voidPayment = backend.useMutation(
    "post",
    "/api/supplier-payments/{paymentId}/void",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: () => toast.success("Pago anulado"),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo anular el pago")),
    },
  );

  return {
    registerAsync: (
      body: components["schemas"]["RegisterSupplierPaymentRequest"],
    ) => register.mutateAsync({ params: { path: { id: orderId } }, body }),
    voidAsync: (paymentId: string, reason: string) =>
      voidPayment.mutateAsync({
        params: { path: { paymentId } },
        body: { reason },
      }),
    isRegistering: register.isPending,
    isVoiding: voidPayment.isPending,
  };
}

/**
 * Va con fetchClient crudo y no con backend.useMutation porque el cliente
 * generado tipa el body como JSON y no sabe armar un FormData (mismo motivo que
 * el comprobante de los abonos en `bookings/_hooks/use-upload-payment-receipt.ts`).
 * enhancedFetch deja que el navegador ponga el boundary del multipart.
 */
export function useUploadSupplierPaymentReceipt() {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: async (input: { paymentId: string; file: File }) => {
      const body = new FormData();
      body.append("file", input.file);

      const { data } = await fetchClient.POST(
        "/api/supplier-payments/{paymentId}/receipt",
        {
          params: { path: { paymentId: input.paymentId } },
          body: body as unknown as { file?: string },
          bodySerializer: (value: unknown) => value as BodyInit,
        },
      );

      return data as SupplierPaymentResponse;
    },
    onSuccess: () => {
      toast.success("Voucher adjuntado");
      for (const path of PURCHASE_ORDER_INVALIDATES) {
        void queryClient.invalidateQueries({ queryKey: ["get", path] });
      }
    },
    // El mensaje del servidor ya explica si el archivo excede el tamaño o el
    // tipo no está aceptado, o si el pago está anulado; se muestra tal cual.
    onError: (error) =>
      toast.error(getErrorMessage(error, "No se pudo subir el voucher")),
  });

  return {
    uploadReceiptAsync: mutation.mutateAsync,
    isUploading: mutation.isPending,
  };
}
