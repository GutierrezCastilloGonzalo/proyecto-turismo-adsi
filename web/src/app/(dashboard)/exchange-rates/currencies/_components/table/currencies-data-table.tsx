"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { type ReactNode, useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { currencyPermissions } from "../../_constants/currency-permissions";
import { useCurrenciesList } from "../../_hooks/use-currencies-list";
import { currenciesColumns } from "./currencies-columns";
import { CurrenciesFilters } from "./currencies-filters";

type CurrenciesDataTableProps = {
  extraToolbarAction?: ReactNode;
};

export function CurrenciesDataTable({
  extraToolbarAction,
}: CurrenciesDataTableProps = {}) {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    currencyPermissions.create.resource,
    currencyPermissions.create.action,
  );
  const canView = canAccessPermission(
    currencyPermissions.view.resource,
    currencyPermissions.view.action,
  );

  const {
    items,
    page,
    size,
    total,
    totalPages,
    setPagination,
    searchTerm,
    setSearch,
    filters,
    updateFilter,
    clearFilters,
    sorting,
    onSortingChange,
    columnVisibility,
    onColumnVisibilityChange,
    isLoading,
  } = useCurrenciesList();

  const columns = useMemo(() => currenciesColumns(), []);

  const serverPagination = useMemo(
    () => ({
      pageIndex: page - 1,
      pageSize: size,
      pageCount: Math.max(1, totalPages),
      total,
      onPaginationChange: (pageIndex: number, pageSize: number) => {
        setPagination({ newPage: pageIndex + 1, newSize: pageSize });
      },
      sorting,
      onSortingChange,
    }),
    [page, size, total, totalPages, setPagination, sorting, onSortingChange],
  );

  return (
    <DataTable
      columns={columns}
      data={items}
      filterPlaceholder="Buscar monedas..."
      isLoading={isLoading}
      strikethroughCondition={(currency) => !currency.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <CurrenciesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(currency) => {
        if (canView) {
          prefetch.currency(currency.id);
          router.push(`/exchange-rates/currencies/${currency.id}`);
        }
      }}
      toolbarActions={
        <>
          {extraToolbarAction}
          {canCreate ? (
            <Button
              nativeButton={false}
              render={<Link href="/exchange-rates/currencies/new" />}
            >
              <PlusIcon data-icon="inline-start" />
              Nueva moneda
            </Button>
          ) : null}
        </>
      }
    />
  );
}
