"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

export type RoleSearchItem = {
  id: string;
  name: string;
  description?: string | null;
};

type Options = {
  enabled?: boolean;
};

/**
 * Hook de búsqueda infinita de roles con paginación server-side.
 */
export function useRolesSearch({ enabled = true }: Options = {}) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();

  const query = useInfiniteQuery({
    queryKey: ["roles-search", normalizedSearch] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/roles", {
        params: {
          query: {
            Page: pageParam,
            PageSize: 20,
            Search: normalizedSearch || undefined,
            IsActive: true,
            IncludeInactive: false,
          },
        },
      });

      if (error || !data) {
        throw new Error("No se pudieron cargar los roles");
      }

      return data;
    },
    getNextPageParam: (lastPage) => {
      if (!lastPage.hasNext) return undefined;
      const page = Number(lastPage.page ?? 1);
      return Number.isFinite(page) ? page + 1 : undefined;
    },
  });

  const allRoles = useMemo((): RoleSearchItem[] => {
    const seen = new Set<string>();
    const items: RoleSearchItem[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const item of page.items ?? []) {
        if (seen.has(item.id)) continue;
        seen.add(item.id);
        items.push({
          id: item.id,
          name: item.name,
          description: item.description,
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
    allRoles,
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
