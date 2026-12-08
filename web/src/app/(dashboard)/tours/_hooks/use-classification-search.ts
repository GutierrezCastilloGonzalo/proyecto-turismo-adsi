"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { useCallback, useMemo, useState } from "react";

import { backendFetch } from "@/lib/api";

export type ClassificationCatalogKind = "categories" | "destinations" | "tags";

export type ClassificationSearchItem = {
  id: string;
  name: string | null;
};

type Options = {
  enabled?: boolean;
};

/**
 * Búsqueda infinita para los 3 catálogos de clasificación del tour, siguiendo
 * el esqueleto de la skill new-async-picker (useInfiniteQuery + allItems/
 * handleSearchChange/handleLoadMore) en vez de un fetch de una sola página.
 *
 * Las 3 queries se declaran siempre (una por kind) y se apagan con `enabled`,
 * igual que el resto de pickers multi-catálogo del tour: el path de
 * openapi-fetch tiene que ser un literal, no puede armarse con una variable.
 *
 * No manda `ExcludeIds`: a diferencia del picker de una sola página, acá el
 * conjunto ya elegido cambiaría la paginación acumulada en cada alta/baja.
 * El filtrado de "ya seleccionado" se hace en el componente, sobre `allItems`.
 */
export function useClassificationSearch(
  kind: ClassificationCatalogKind,
  { enabled = true }: Options = {},
) {
  const [search, setSearch] = useState("");
  const normalizedSearch = search.trim();

  const categoriesQuery = useInfiniteQuery({
    queryKey: [
      "classification-search",
      "categories",
      normalizedSearch,
    ] as const,
    enabled: enabled && kind === "categories",
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/tour-categories", {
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
      if (error || !data)
        throw new Error("No se pudieron cargar las categorías");
      return data;
    },
    getNextPageParam: (lastPage) =>
      lastPage.hasNext ? Number(lastPage.page ?? 1) + 1 : undefined,
  });

  const destinationsQuery = useInfiniteQuery({
    queryKey: [
      "classification-search",
      "destinations",
      normalizedSearch,
    ] as const,
    enabled: enabled && kind === "destinations",
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/destinations", {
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
      if (error || !data) throw new Error("No se pudieron cargar los destinos");
      return data;
    },
    getNextPageParam: (lastPage) =>
      lastPage.hasNext ? Number(lastPage.page ?? 1) + 1 : undefined,
  });

  const tagsQuery = useInfiniteQuery({
    queryKey: ["classification-search", "tags", normalizedSearch] as const,
    enabled: enabled && kind === "tags",
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/tags", {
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
      if (error || !data) throw new Error("No se pudieron cargar los tags");
      return data;
    },
    getNextPageParam: (lastPage) =>
      lastPage.hasNext ? Number(lastPage.page ?? 1) + 1 : undefined,
  });

  const byKind = {
    categories: categoriesQuery,
    destinations: destinationsQuery,
    tags: tagsQuery,
  };
  const query = byKind[kind];

  const allItems = useMemo((): ClassificationSearchItem[] => {
    const seen = new Set<string>();
    const items: ClassificationSearchItem[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const item of page.items ?? []) {
        if (seen.has(item.id)) continue;
        seen.add(item.id);
        items.push({ id: item.id, name: item.name ?? null });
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
    isFetchingNextPage: query.isFetchingNextPage,
    isError: query.isError,
    hasNextPage: Boolean(query.hasNextPage),
    refetch: query.refetch,
  };
}
