"use client";

import { backend } from "@/lib/api";

/**
 * Las dos vistas transversales de cobranzas. Existen porque el resto del módulo está scopeado a
 * una reserva: quien aprueba contra el banco no sabe en qué reservas hay algo esperando, y nadie
 * podía preguntar qué reservas deben plata sin recorrerlas una por una.
 */

type InboxFilters = {
  status?: string;
  search?: string;
  page: number;
  pageSize: number;
};

export function usePaymentsInbox(filters: InboxFilters, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/payments",
    {
      params: {
        query: {
          Status: filters.status || undefined,
          Search: filters.search || undefined,
          Page: filters.page,
          PageSize: filters.pageSize,
        },
      },
    },
    { enabled },
  );
}

type ReceivableFilters = {
  search?: string;
  onlyWithBalance: boolean;
  page: number;
  pageSize: number;
};

export function useReceivables(filters: ReceivableFilters, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/receivables",
    {
      params: {
        query: {
          Search: filters.search || undefined,
          OnlyWithBalance: filters.onlyWithBalance,
          Page: filters.page,
          PageSize: filters.pageSize,
        },
      },
    },
    { enabled },
  );
}
