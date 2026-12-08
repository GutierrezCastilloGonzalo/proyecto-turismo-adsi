"use client";

import type { SortingState } from "@tanstack/react-table";
import { useCallback, useMemo, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { sortingStateToApiSort } from "@/components/data-table/types/custom-pagination";
import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";
import {
  type SupplierCategoryListFilters,
  useSupplierCategoriesTableStore,
  useTableColumnVisibility,
} from "@/stores/table-states";

const SUPPLIER_CATEGORY_SORT_COLUMN_MAP: Record<string, string> = {
  name: "name",
  isActive: "isActive",
  createdAt: "createdAt",
};

export function useSupplierCategoriesList() {
  const store = useSupplierCategoriesTableStore();
  const { columnVisibility, onColumnVisibilityChange } =
    useTableColumnVisibility(store);
  const { page, size, filters, search, sorting } = store;
  const [searchTerm, setSearchTerm] = useState(() => store.search);

  const { sortBy, sortDir } = useMemo(
    () => sortingStateToApiSort(sorting, SUPPLIER_CATEGORY_SORT_COLUMN_MAP),
    [sorting],
  );

  const debouncedSetSearch = useDebouncedCallback((searchValue: string) => {
    store.setSearch(searchValue);
    store.resetPagination();
  }, 500);

  const isActive = filters.isActive;
  let queryIsActive: boolean | undefined;
  let queryIncludeInactive: boolean | undefined;

  if (isActive === true) {
    queryIsActive = true;
    queryIncludeInactive = false;
  } else if (isActive === false) {
    queryIsActive = false;
    queryIncludeInactive = true;
  } else {
    queryIncludeInactive = true;
  }

  const query = backend.useQuery("get", "/api/supplier-categories", {
    params: {
      query: {
        Page: page,
        PageSize: size,
        Search: search.trim() || undefined,
        IsActive: queryIsActive,
        IncludeInactive: queryIncludeInactive,
        SortBy: sortBy?.length ? sortBy : undefined,
        SortDir: sortDir?.length
          ? (sortDir as components["schemas"]["SortDirection"][])
          : undefined,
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

  const handleSortingChange = useCallback(
    (next: SortingState) => {
      store.setSorting(next.length <= 1 ? next : next.slice(0, 1));
      store.resetPagination();
    },
    [store],
  );

  const updateFilter = useCallback(
    <K extends keyof SupplierCategoryListFilters>(
      key: K,
      value: SupplierCategoryListFilters[K] | undefined,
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
    filters: {
      isActive: filters.isActive,
    } satisfies SupplierCategoryListFilters,
    updateFilter,
    clearFilters,
    sorting,
    onSortingChange: handleSortingChange,
    columnVisibility,
    onColumnVisibilityChange,
    isLoading: query.isLoading,
    isFetching: query.isFetching,
    isError: query.isError,
    refetch: query.refetch,
  };
}
