"use client";

import { keepPreviousData } from "@tanstack/react-query";

import { backend } from "@/lib/api";

export type PayablesFilters = {
  supplierId: string | null;
  currencyId: string | null;
  /** `yyyy-MM-dd`, incluye ese día; vacío = sin filtro. */
  dueBefore: string;
  page: number;
  pageSize: number;
};

/**
 * Cuentas por pagar: órdenes enviadas o confirmadas con saldo, por vencimiento,
 * con el saldo total por moneda de todo el filtro (no sólo de la página).
 */
export function usePayables(filters: PayablesFilters, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/payables",
    {
      params: {
        query: {
          SupplierId: filters.supplierId || undefined,
          CurrencyId: filters.currencyId || undefined,
          DueBefore: filters.dueBefore || undefined,
          Page: filters.page,
          PageSize: filters.pageSize,
        },
      },
    },
    { enabled, placeholderData: keepPreviousData },
  );
}

export type PurchaseOrdersFilters = {
  supplierId: string | null;
  status: string;
  page: number;
  pageSize: number;
};

/**
 * Listado general de órdenes de compra (incluye borradores, enviadas, confirmadas y anuladas).
 */
export function usePurchaseOrdersList(
  filters: PurchaseOrdersFilters,
  enabled = true,
) {
  return backend.useQuery(
    "get",
    "/api/purchase-orders",
    {
      params: {
        query: {
          SupplierId: filters.supplierId || undefined,
          Status: filters.status || undefined,
          Page: filters.page,
          PageSize: filters.pageSize,
        },
      },
    },
    { enabled, placeholderData: keepPreviousData },
  );
}
