"use client";

import { toast } from "sonner";

import { backend, getErrorMessage } from "@/lib/api";
import type { components } from "@/lib/api-types";

import { PURCHASE_ORDER_INVALIDATES } from "./use-purchase-order";

/**
 * Transiciones (enviar, confirmar, anular) y datos (notas, vencimiento) de una
 * orden. Cada error lo avisa el hook con el `detail` de la API; quien llama
 * sólo decide si cierra su diálogo.
 */
export function usePurchaseOrderActions(orderId: string) {
  const update = backend.useMutation("put", "/api/purchase-orders/{id}", {
    meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
    onSuccess: () => toast.success("Datos de la orden guardados"),
    onError: (error) =>
      toast.error(getErrorMessage(error, "No se pudo guardar la orden")),
  });
  const send = backend.useMutation("post", "/api/purchase-orders/{id}/send", {
    meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
    onSuccess: (order) => toast.success(`Orden ${order.code} enviada`),
    onError: (error) =>
      toast.error(getErrorMessage(error, "No se pudo enviar la orden")),
  });
  const confirm = backend.useMutation(
    "post",
    "/api/purchase-orders/{id}/confirm",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: (order) => toast.success(`Orden ${order.code} confirmada`),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo confirmar la orden")),
    },
  );
  const cancel = backend.useMutation(
    "post",
    "/api/purchase-orders/{id}/cancel",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: (order) => toast.success(`Orden ${order.code} anulada`),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo anular la orden")),
    },
  );

  const path = { id: orderId };

  return {
    updateAsync: (body: components["schemas"]["UpdatePurchaseOrderRequest"]) =>
      update.mutateAsync({ params: { path }, body }),
    sendAsync: () => send.mutateAsync({ params: { path } }),
    confirmAsync: (confirmationCode: string) =>
      confirm.mutateAsync({ params: { path }, body: { confirmationCode } }),
    cancelAsync: (reason: string) =>
      cancel.mutateAsync({ params: { path }, body: { reason } }),
    isUpdating: update.isPending,
    isSending: send.isPending,
    isConfirming: confirm.isPending,
    isCancelling: cancel.isPending,
  };
}
