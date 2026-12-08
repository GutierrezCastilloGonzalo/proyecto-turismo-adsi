"use client";

import { keepPreviousData } from "@tanstack/react-query";

import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type PurchaseOrderSummaryResponse =
  components["schemas"]["PurchaseOrderSummaryResponse"];

export type SupplierPurchaseOrdersFilters = {
  /** `DRAFT` | `SENT` | `CONFIRMED` | `CANCELLED`; `null` = todos. */
  status: string | null;
  page: number;
  pageSize: number;
};

/**
 * Órdenes de compra del proveedor, de la más nueva a la más vieja (anuladas
 * incluidas). La ruta está en `PURCHASE_ORDER_INVALIDATES`, así que cualquier
 * cambio de una orden o de sus pagos refresca la sección "Órdenes de
 * compra/servicios" de la ficha.
 */
export function useSupplierPurchaseOrders(
  supplierId: string,
  filters: SupplierPurchaseOrdersFilters,
  enabled = true,
) {
  return backend.useQuery(
    "get",
    "/api/purchase-orders",
    {
      params: {
        query: {
          SupplierId: supplierId,
          Status: filters.status ?? undefined,
          Page: filters.page,
          PageSize: filters.pageSize,
        },
      },
    },
    {
      enabled: Boolean(supplierId) && enabled,
      placeholderData: keepPreviousData,
    },
  );
}
