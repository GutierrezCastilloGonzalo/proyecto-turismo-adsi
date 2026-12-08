"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { tourPermissions } from "../../_constants/tour-permissions";
import { useToursList } from "../../_hooks/use-tours-list";
import { toursColumns } from "./tours-columns";
import { ToursFilters } from "./tours-filters";

export function ToursDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    tourPermissions.create.resource,
    tourPermissions.create.action,
  );
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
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
  } = useToursList();

  const columns = useMemo(() => toursColumns(), []);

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
      filterPlaceholder="Buscar tours por nombre..."
      isLoading={isLoading}
      strikethroughCondition={(tour) => !tour.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <ToursFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(tour) => {
        if (canView) {
          prefetch.tour(tour.id);
          router.push(`/tours/${tour.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/tours/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nuevo tour
          </Button>
        ) : null
      }
    />
  );
}
