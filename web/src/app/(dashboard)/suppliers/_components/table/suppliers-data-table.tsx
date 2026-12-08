"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { supplierPermissions } from "../../_constants/supplier-permissions";
import { useSuppliersList } from "../../_hooks/use-suppliers-list";
import { suppliersColumns } from "./suppliers-columns";
import { SuppliersFilters } from "./suppliers-filters";

export function SuppliersDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    supplierPermissions.create.resource,
    supplierPermissions.create.action,
  );
  const canView = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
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
  } = useSuppliersList();

  const columns = useMemo(() => suppliersColumns(), []);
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
      filterPlaceholder="Buscar proveedores..."
      isLoading={isLoading}
      strikethroughCondition={(supplier) => !supplier.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <SuppliersFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={
        filters.isActive !== undefined || Boolean(filters.categoryId)
      }
      onClearAll={clearFilters}
      onClickRow={(supplier) => {
        if (canView) {
          prefetch.supplier(supplier.id);
          router.push(`/suppliers/${supplier.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/suppliers/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nuevo proveedor
          </Button>
        ) : null
      }
    />
  );
}
