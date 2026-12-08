"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { type ReactNode, useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { exchangeRatePermissions } from "../../_constants/exchange-rate-permissions";
import { useExchangeRatesList } from "../../_hooks/use-exchange-rates";
import { exchangeRatesColumns } from "./exchange-rates-columns";
import { ExchangeRatesFilters } from "./exchange-rates-filters";

type ExchangeRatesDataTableProps = {
  extraToolbarAction?: ReactNode;
};

export function ExchangeRatesDataTable({
  extraToolbarAction,
}: ExchangeRatesDataTableProps = {}) {
  const router = useRouter();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    exchangeRatePermissions.create.resource,
    exchangeRatePermissions.create.action,
  );
  const canView = canAccessPermission(
    exchangeRatePermissions.view.resource,
    exchangeRatePermissions.view.action,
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
  } = useExchangeRatesList();

  const columns = useMemo(() => exchangeRatesColumns(), []);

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

  const hasActiveFilters =
    filters.isActive !== undefined ||
    !!filters.fromRateDate ||
    !!filters.toRateDate ||
    !!filters.baseCurrency ||
    !!filters.targetCurrency;

  return (
    <DataTable
      columns={columns}
      data={items}
      filterPlaceholder="Buscar cotizaciones..."
      isLoading={isLoading}
      strikethroughCondition={(item) => !item.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <ExchangeRatesFilters filters={filters} onFilterChange={updateFilter} />
      }
      hasActiveFilters={hasActiveFilters}
      onClearAll={clearFilters}
      onClickRow={(item) => {
        if (canView) {
          router.push(`/exchange-rates/${item.id}`);
        }
      }}
      toolbarActions={
        <>
          {extraToolbarAction}
          {canCreate ? (
            <Button render={<Link href="/exchange-rates/new" />}>
              <PlusIcon data-icon="inline-start" />
              Nuevo tipo de cambio
            </Button>
          ) : null}
        </>
      }
    />
  );
}
