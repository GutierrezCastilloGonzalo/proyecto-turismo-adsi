"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { servicePermissions } from "../../_constants/service-permissions";
import { useServicesList } from "../../_hooks/use-services-list";
import { servicesColumns } from "./services-columns";
import { ServicesFilters } from "./services-filters";

export function ServicesDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    servicePermissions.create.resource,
    servicePermissions.create.action,
  );
  const canView = canAccessPermission(
    servicePermissions.view.resource,
    servicePermissions.view.action,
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
  } = useServicesList();

  const columns = useMemo(() => servicesColumns(), []);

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
      filterPlaceholder="Buscar servicios por nombre..."
      isLoading={isLoading}
      strikethroughCondition={(service) => !service.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <ServicesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(service) => {
        if (canView) {
          prefetch.service(service.id);
          router.push(`/services/${service.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/services/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nuevo servicio
          </Button>
        ) : null
      }
    />
  );
}
