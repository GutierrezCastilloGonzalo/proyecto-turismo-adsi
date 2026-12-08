"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { supplierCategoryPermissions } from "../../_constants/supplier-category-permissions";
import { useSupplierCategoriesList } from "../../_hooks/use-supplier-categories-list";
import { supplierCategoriesColumns } from "./supplier-categories-columns";
import { SupplierCategoriesFilters } from "./supplier-categories-filters";

export function SupplierCategoriesDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    supplierCategoryPermissions.create.resource,
    supplierCategoryPermissions.create.action,
  );
  const canView = canAccessPermission(
    supplierCategoryPermissions.view.resource,
    supplierCategoryPermissions.view.action,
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
  } = useSupplierCategoriesList();

  const columns = useMemo(() => supplierCategoriesColumns(), []);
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
      filterPlaceholder="Buscar categorías..."
      isLoading={isLoading}
      strikethroughCondition={(category) => !category.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <SupplierCategoriesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(supplierCategory) => {
        if (canView) {
          prefetch.supplierCategory(supplierCategory.id);
          router.push(`/suppliers/categories/${supplierCategory.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/suppliers/categories/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nueva categoría
          </Button>
        ) : null
      }
    />
  );
}
