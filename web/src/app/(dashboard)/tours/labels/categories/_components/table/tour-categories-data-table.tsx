"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { tourCategoryPermissions } from "../../_constants/tour-category-permissions";
import { useTourCategoriesList } from "../../_hooks/use-tour-categories-list";
import { tourCategoriesColumns } from "./tour-categories-columns";
import { TourCategoriesFilters } from "./tour-categories-filters";

export function TourCategoriesDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    tourCategoryPermissions.create.resource,
    tourCategoryPermissions.create.action,
  );
  const canView = canAccessPermission(
    tourCategoryPermissions.view.resource,
    tourCategoryPermissions.view.action,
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
  } = useTourCategoriesList();

  const columns = useMemo(() => tourCategoriesColumns(), []);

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
      filterPlaceholder="Buscar categorías por nombre..."
      isLoading={isLoading}
      strikethroughCondition={(tourCategory) => !tourCategory.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <TourCategoriesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(tourCategory) => {
        if (canView) {
          prefetch.tourCategory(tourCategory.id);
          router.push(`/tours/labels/categories/${tourCategory.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/tours/labels/categories/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nueva categoría
          </Button>
        ) : null
      }
    />
  );
}
