"use client";

import { toast } from "sonner";

import { backend, getErrorMessage } from "@/lib/api";
import type { components } from "@/lib/api-types";

import { PURCHASE_ORDER_INVALIDATES } from "./use-purchase-order";

/**
 * Líneas de un borrador: cantidad y precio pactados con el proveedor, o
 * quitarla (libera el costo del itinerario, por eso se invalida también la
 * lista de la reserva). La API lo rechaza fuera de borrador.
 */
export function usePurchaseOrderLines(orderId: string) {
  const update = backend.useMutation(
    "put",
    "/api/purchase-orders/{id}/lines/{lineId}",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: () => toast.success("Línea actualizada"),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo actualizar la línea")),
    },
  );
  const remove = backend.useMutation(
    "delete",
    "/api/purchase-orders/{id}/lines/{lineId}",
    {
      meta: { invalidates: PURCHASE_ORDER_INVALIDATES },
      onSuccess: () => toast.success("Línea quitada de la orden"),
      onError: (error) =>
        toast.error(getErrorMessage(error, "No se pudo quitar la línea")),
    },
  );

  return {
    updateLineAsync: (
      lineId: string,
      body: components["schemas"]["UpdatePurchaseOrderLineRequest"],
    ) =>
      update.mutateAsync({ params: { path: { id: orderId, lineId } }, body }),
    removeLineAsync: (lineId: string) =>
      remove.mutateAsync({ params: { path: { id: orderId, lineId } } }),
    isUpdating: update.isPending,
    isRemoving: remove.isPending,
  };
}
