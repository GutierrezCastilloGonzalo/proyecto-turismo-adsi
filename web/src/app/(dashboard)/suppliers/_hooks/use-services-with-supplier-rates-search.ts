"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

/**
 * Servicios que al menos un proveedor ya factura (`GET /api/supplier-services/services`), no el
 * catálogo completo de `/api/services`: cargar un costo de itinerario sin proveedor ni tarifa no
 * tiene con qué autocompletarse.
 */
export function useServicesWithSupplierRatesSearch({
  enabled = true,
}: {
  enabled?: boolean;
} = {}) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();

  const query = useInfiniteQuery({
    queryKey: [
      "services-with-supplier-rates-search",
      normalizedSearch,
    ] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET(
        "/api/supplier-services/services",
        {
          params: {
            query: {
              Page: pageParam,
              PageSize: 20,
              Search: normalizedSearch || undefined,
              IsActive: true,
              IncludeInactive: false,
            },
          },
        },
      );
      if (error || !data)
        throw new Error("No se pudieron cargar los servicios");
      return data;
    },
    getNextPageParam: (lastPage) =>
      lastPage.hasNext ? Number(lastPage.page ?? 1) + 1 : undefined,
  });

  const items = useMemo(() => {
    const seen = new Set<string>();
    const result: { id: string; label: string }[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const row of page.items ?? []) {
        if (!row.id || seen.has(row.id)) continue;
        seen.add(row.id);
        result.push({
          id: row.id,
          label: row.name?.trim() || "Servicio sin nombre",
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
