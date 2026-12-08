"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

export type AccountSearchItem = {
  id: string;
  label: string;
  email: string;
};

type Options = {
  preselectedIds?: string[];
  roleId?: string | null;
  enabled?: boolean;
};

/**
 * Hook de búsqueda infinita de cuentas con paginación server-side y debounce.
 */
export function useAccountsSearch({
  preselectedIds,
  roleId,
  enabled = true,
}: Options = {}) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();
  const frozenPreselected = preselectedIds?.length ? preselectedIds : undefined;
  const frozenRoleId = roleId || undefined;

  const query = useInfiniteQuery({
    queryKey: [
      "accounts-search",
      normalizedSearch,
      frozenPreselected,
      frozenRoleId,
    ] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/accounts", {
        params: {
          query: {
            Page: pageParam,
            PageSize: 20,
            Search: normalizedSearch || undefined,
            PreselectedIds:
              pageParam === 1 && !frozenRoleId ? frozenPreselected : undefined,
            IsActive: true,
            IncludeInactive: false,
            RoleId: frozenRoleId,
          },
        },
      });

      if (error || !data) {
        const message =
          typeof error === "object" &&
          error !== null &&
          "message" in error &&
          typeof (error as { message?: unknown }).message === "string"
            ? (error as { message: string }).message
            : "No se pudieron cargar los usuarios";
        throw new Error(message);
      }

      return data;
    },
    getNextPageParam: (lastPage) => {
      if (!lastPage.hasNext) return undefined;
      const page = Number(lastPage.page ?? 1);
      return Number.isFinite(page) ? page + 1 : undefined;
    },
  });

  const allItems = useMemo((): AccountSearchItem[] => {
    const seen = new Set<string>();
    const items: AccountSearchItem[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const item of page.items ?? []) {
        if (seen.has(item.id)) continue;
        seen.add(item.id);
        const label = (item.displayName?.trim() || item.email).trim();
        items.push({ id: item.id, label, email: item.email });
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
    total: Number(query.data?.pages[0]?.total ?? allItems.length),
  };
}
