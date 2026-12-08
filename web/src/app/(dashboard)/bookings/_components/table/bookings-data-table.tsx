"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { bookingPermissions } from "../../_constants/booking-permissions";
import { useBookingsList } from "../../_hooks/use-bookings-list";
import { bookingsColumns } from "./bookings-columns";
import { BookingsFilters } from "./bookings-filters";

export function BookingsDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    bookingPermissions.create.resource,
    bookingPermissions.create.action,
  );
  const canView = canAccessPermission(
    bookingPermissions.view.resource,
    bookingPermissions.view.action,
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
  } = useBookingsList();

  const columns = useMemo(() => bookingsColumns(), []);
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
      filterPlaceholder="Buscar por código..."
      isLoading={isLoading}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <BookingsFilters
          filters={filters}
          onStatusChange={(value) => updateFilter("status", value)}
        />
      }
      hasActiveFilters={filters.status !== undefined}
      onClearAll={clearFilters}
      onClickRow={(booking) => {
        if (canView) {
          prefetch.booking(booking.id);
          router.push(`/bookings/${booking.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/bookings/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nueva cotización
          </Button>
        ) : null
      }
    />
  );
}
