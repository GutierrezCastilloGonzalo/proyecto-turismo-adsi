"use client";

import { useMemo } from "react";
import { toast } from "sonner";

import { backend, getErrorMessage } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type PurchaseOrderResponse =
  components["schemas"]["PurchaseOrderResponse"];
export type GeneratePurchaseOrdersResponse =
  components["schemas"]["GeneratePurchaseOrdersResponse"];

const PURCHASE_ORDERS_PATH = "/api/bookings/{bookingId}/purchase-orders";

/** Una orden anulada suelta sus costos: sólo estas tres cuentan como compra. */
export type LivePurchaseOrderStatus = "DRAFT" | "SENT" | "CONFIRMED";

/** En qué orden viva está un costo del itinerario. */
export type CostPurchaseState = {
  status: LivePurchaseOrderStatus;
  orderId: string;
  orderCode: string;
};

const LIVE_STATUSES: ReadonlySet<string> = new Set<LivePurchaseOrderStatus>([
  "DRAFT",
  "SENT",
  "CONFIRMED",
]);

function isLiveStatus(status: string): status is LivePurchaseOrderStatus {
  return LIVE_STATUSES.has(status);
}

/**
 * Costo → orden viva que lo compra. La API garantiza a lo sumo una línea viva
 * por costo (índice único parcial), así que no hay empates que resolver.
 */
export function buildCostPurchaseStates(
  orders: readonly PurchaseOrderResponse[],
): Map<string, CostPurchaseState> {
  const map = new Map<string, CostPurchaseState>();
  for (const order of orders) {
    if (!isLiveStatus(order.status)) continue;
    for (const line of order.lines) {
      if (!line.bookingItineraryCostId) continue;
      map.set(line.bookingItineraryCostId, {
        status: order.status,
        orderId: order.id,
        orderCode: order.code,
      });
    }
  }
  return map;
}

/**
 * Las órdenes de la reserva. Una sola query para el itinerario (badges) y la
 * pestaña Compras: misma clave, misma caché, y las mutaciones del detalle de
 * la orden la invalidan.
 */
export function useBookingPurchaseOrders(bookingId: string, enabled: boolean) {
  return backend.useQuery(
    "get",
    PURCHASE_ORDERS_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

/**
 * El estado de compra de cada costo sale de las órdenes de la reserva: no hay
 * endpoint por costo.
 */
export function useItineraryPurchases(bookingId: string, enabled: boolean) {
  const query = useBookingPurchaseOrders(bookingId, enabled);
  const stateByCostId = useMemo(
    () => buildCostPurchaseStates(query.data ?? []),
    [query.data],
  );
  // Mientras no carga, el mapa vacío diría "Sin compra" de todo: no se pinta.
  return {
    stateByCostId,
    isLoaded: query.isSuccess,
    isError: query.isError,
  };
}

/**
 * Sin `costIds` (cuerpo `{}`) la API toma todos los costos elegibles de la reserva; con
 * lista, sólo esos. El resumen (creadas / ampliadas / omitidas) lo muestra
 * quien llama: un costo suelto y el botón general lo cuentan distinto.
 */
export function useGeneratePurchaseOrders(bookingId: string) {
  const mutation = backend.useMutation(
    "post",
    `${PURCHASE_ORDERS_PATH}/generate`,
    {
      meta: {
        invalidates: [
          PURCHASE_ORDERS_PATH,
          "/api/purchase-orders/{id}",
          "/api/purchase-orders",
        ],
      },
      onError: (error) =>
        toast.error(
          getErrorMessage(error, "No se pudieron generar las compras"),
        ),
    },
  );
  return {
    generateAsync: (costIds?: string[]) =>
      mutation.mutateAsync({
        params: { path: { bookingId } },
        // {} = costIds null = todos los elegibles.
        body: costIds ? { costIds } : {},
      }),
    isPending: mutation.isPending,
  };
}
