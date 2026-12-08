"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

export type CurrencySearchItem = {
  id: string;
  code: string;
  symbol: string;
  label: string;
};

type Options = {
  preselectedIds?: string[];
  enabled?: boolean;
};

/**
 * Búsqueda infinita de monedas con paginación server-side. El catálogo ISO 4217
 * completo tiene ~180 entradas — no tiene sentido traerlas todas de una, por
 * eso este hook reemplaza a un fetch único de 100 ítems en cualquier selector
 * de moneda.
 */
export function useCurrencySearch({
  preselectedIds,
  enabled = true,
}: Options = {}) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();
  const frozenPreselected = preselectedIds?.length ? preselectedIds : undefined;

  const query = useInfiniteQuery({
    queryKey: ["currency-search", normalizedSearch, frozenPreselected] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/currencies", {
        params: {
          query: {
            Page: pageParam,
            PageSize: 20,
            Search: normalizedSearch || undefined,
            PreselectedIds: pageParam === 1 ? frozenPreselected : undefined,
            IsActive: true,
            IncludeInactive: false,
          },
        },
      });

      if (error || !data) throw new Error("No se pudieron cargar las monedas");
      return data;
    },
    getNextPageParam: (lastPage) => {
      if (!lastPage.hasNext) return undefined;
      const page = Number(lastPage.page ?? 1);
      return Number.isFinite(page) ? page + 1 : undefined;
    },
  });

  const allItems = useMemo((): CurrencySearchItem[] => {
    const seen = new Set<string>();
    const items: CurrencySearchItem[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const item of page.items ?? []) {
        if (seen.has(item.id)) continue;
        seen.add(item.id);
        const name = item.name ?? item.officialName;
        items.push({
          id: item.id,
          code: item.code,
          symbol: item.symbol,
          label: `${item.code} (${item.symbol}) — ${name}`,
        });
      }
    }
    return items;
  }, [query.data?.pages]);

  const handleSearchChange = useCallback((value: string) => {
    setSearch(value);
  }, []);

  const handleLoadMore = useCallback(() => {
    if (query.hasNextPage && !query.isFetchingNextPage) {
      void query.fetchNextPage();
    }
  }, [query]);

  return {
    search,
    allItems,
    handleSearchChange,
    handleLoadMore,
    isLoading:
      query.isLoading || (query.isFetching && !query.isFetchingNextPage),
    isFetching: query.isFetching,
    isFetchingNextPage: query.isFetchingNextPage,
    isError: query.isError,
    hasNextPage: Boolean(query.hasNextPage),
    refetch: query.refetch,
  };
}
