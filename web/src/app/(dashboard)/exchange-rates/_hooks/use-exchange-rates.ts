"use client";

import type { SortingState } from "@tanstack/react-table";
import { useCallback, useMemo, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { sortingStateToApiSort } from "@/components/data-table/types/custom-pagination";
import { backend } from "@/lib/api";
import {
  type ExchangeRateListFilters,
  useExchangeRatesTableStore,
  useTableColumnVisibility,
} from "@/stores/table-states";

const EXCHANGE_RATE_SORT_COLUMN_MAP: Record<string, string> = {
  rateDate: "rateDate",
  baseCurrency: "baseCurrency",
  targetCurrency: "targetCurrency",
  buyRate: "buyRate",
  sellRate: "sellRate",
  isActive: "isActive",
  createdAt: "createdAt",
};

export function useExchangeRatesList() {
  const store = useExchangeRatesTableStore();
  const { columnVisibility, onColumnVisibilityChange } =
    useTableColumnVisibility(store);
  const { page, size, filters, search, sorting } = store;
  const [searchTerm, setSearchTerm] = useState(() => store.search);

  const { sortBy, sortDir } = useMemo(
    () => sortingStateToApiSort(sorting, EXCHANGE_RATE_SORT_COLUMN_MAP),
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

  const query = backend.useQuery("get", "/api/pricing/exchange-rates", {
    params: {
      query: {
        Page: page,
        PageSize: size,
        Search: search.trim() || undefined,
        BaseCurrency: filters.baseCurrency?.trim() || undefined,
        TargetCurrency: filters.targetCurrency?.trim() || undefined,
        FromRateDate: filters.fromRateDate || undefined,
        ToRateDate: filters.toRateDate || undefined,
        IsActive: queryIsActive,
        IncludeInactive: queryIncludeInactive,
        SortBy: sortBy?.length ? sortBy : undefined,
        SortDir: sortDir?.length ? sortDir : undefined,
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
    <K extends keyof ExchangeRateListFilters>(
      key: K,
      value: ExchangeRateListFilters[K] | undefined,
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
      baseCurrency: filters.baseCurrency,
      targetCurrency: filters.targetCurrency,
      fromRateDate: filters.fromRateDate,
      toRateDate: filters.toRateDate,
      isActive: filters.isActive,
    } satisfies ExchangeRateListFilters,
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

export function useLatestExchangeRate(
  baseCurrency = "USD",
  targetCurrency = "PEN",
) {
  return backend.useQuery("get", "/api/pricing/exchange-rates/latest", {
    params: {
      query: {
        baseCurrency,
        targetCurrency,
      },
    },
    retry: false,
  });
}
