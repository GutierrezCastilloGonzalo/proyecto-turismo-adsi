"use client";

import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type PurchaseOrderResponse =
  components["schemas"]["PurchaseOrderResponse"];
export type PurchaseOrderLineResponse =
  components["schemas"]["PurchaseOrderLineResponse"];
export type SupplierPaymentResponse =
  components["schemas"]["SupplierPaymentResponse"];

/**
 * Una orden se ve en cuatro lugares: su detalle, la lista de la reserva (que
 * alimenta los badges del itinerario y la pestaña Compras), las cuentas por
 * pagar y la sección "Órdenes de compra/servicios" de la ficha del proveedor
 * (`/api/purchase-orders`). Toda mutación de la orden o de sus pagos invalida
 * los cuatro.
 */
export const PURCHASE_ORDER_INVALIDATES = [
  "/api/purchase-orders/{id}",
  "/api/bookings/{bookingId}/purchase-orders",
  "/api/payables",
  "/api/purchase-orders",
] as const;

export function usePurchaseOrder(orderId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/purchase-orders/{id}",
    { params: { path: { id: orderId } } },
    {
      enabled: Boolean(orderId) && enabled,
      retry: (count, error) =>
        (error as { status?: number })?.status !== 404 && count < 1,
    },
  );
}
