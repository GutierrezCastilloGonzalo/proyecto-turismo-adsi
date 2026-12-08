"use client";

import { useCallback, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { backend } from "@/lib/api";
import {
  type IncidentListFilters,
  useIncidentsTableStore,
  useTableColumnVisibility,
} from "@/stores/table-states";

export function useIncidentsList() {
  const store = useIncidentsTableStore();
  const { columnVisibility, onColumnVisibilityChange } =
    useTableColumnVisibility(store);
  const { page, size, filters, search } = store;
  const [searchTerm, setSearchTerm] = useState(() => store.search);

  const debouncedSetSearch = useDebouncedCallback((searchValue: string) => {
    store.setSearch(searchValue);
    store.resetPagination();
  }, 500);

  const query = backend.useQuery("get", "/api/incidents", {
    params: {
      query: {
        Page: page,
        PageSize: size,
        Search: search.trim() || undefined,
        Status: filters.status,
      },
    },
  });

  const setSearch = useCallback(
    (searchValue: string) => {
      setSearchTerm(searchValue);
      debouncedSetSearch(searchValue);
    },
    [debouncedSetSearch],
  );

  const setPagination = useCallback(
    ({ newPage, newSize }: { newPage: number; newSize: number }) => {
      store.setPagination(newPage, newSize);
    },
    [store],
  );

  const updateFilter = useCallback(
    <K extends keyof IncidentListFilters>(
      key: K,
      value: IncidentListFilters[K] | undefined,
    ) => {
      store.updateFilter(key, value);
    },
    [store],
  );

  const clearFilters = useCallback(() => {
    store.clearFilters();
    store.setSearch("");
    setSearchTerm("");
  }, [store]);

  return {
    items: query.data?.items ?? [],
    page,
    size,
    total: Number(query.data?.total ?? 0),
    totalPages: Number(query.data?.totalPages ?? 0),
    setPagination,
    searchTerm,
    setSearch,
    filters: { status: filters.status } satisfies IncidentListFilters,
    updateFilter,
    clearFilters,
    columnVisibility,
    onColumnVisibilityChange,
    isLoading: query.isLoading,
  };
}
