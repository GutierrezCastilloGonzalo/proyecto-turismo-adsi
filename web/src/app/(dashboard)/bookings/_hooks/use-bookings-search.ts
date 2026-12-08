"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

/**
 * Picker de reservas para el incidente reportado desde una Salida: ahí no hay
 * un bookingId único en contexto (una salida agrupa varias reservas), así que
 * hay que buscarlo. Mismo molde que useSuppliersSearch.
 */
export function useBookingsSearch({
  enabled = true,
}: {
  enabled?: boolean;
} = {}) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();

  const query = useInfiniteQuery({
    queryKey: ["bookings-search", normalizedSearch] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/bookings", {
        params: {
          query: {
            Page: pageParam,
            PageSize: 20,
            Search: normalizedSearch || undefined,
          },
        },
      });
      if (error || !data) throw new Error("No se pudieron cargar las reservas");
      return data;
    },
    getNextPageParam: (lastPage) =>
      lastPage.hasNext ? Number(lastPage.page ?? 1) + 1 : undefined,
  });

  const items = useMemo(() => {
    const seen = new Set<string>();
    const result: { id: string; label: string; sublabel?: string | null }[] =
      [];
    for (const page of query.data?.pages ?? []) {
      for (const row of page.items ?? []) {
        if (!row.id || seen.has(row.id)) continue;
        seen.add(row.id);
        result.push({
          id: row.id,
          label: row.code,
          sublabel: row.customerName ?? undefined,
        });
      }
    }
    return result;
  }, [query.data?.pages]);

  const onSearchChange = useCallback((value: string) => {
    setSearch(value);
  }, []);

  return {
    items,
    onSearchChange,
    isLoading: query.isLoading,
    hasNextPage: Boolean(query.hasNextPage),
    isFetchingNextPage: query.isFetchingNextPage,
    fetchNextPage: query.fetchNextPage,
  };
}
