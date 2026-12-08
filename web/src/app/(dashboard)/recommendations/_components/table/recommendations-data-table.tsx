"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { recommendationPermissions } from "../../_constants/recommendation-permissions";
import { useRecommendationsList } from "../../_hooks/use-recommendations-list";
import { recommendationsColumns } from "./recommendations-columns";
import { RecommendationsFilters } from "./recommendations-filters";

export function RecommendationsDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    recommendationPermissions.create.resource,
    recommendationPermissions.create.action,
  );
  const canView = canAccessPermission(
    recommendationPermissions.view.resource,
    recommendationPermissions.view.action,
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
  } = useRecommendationsList();

  const columns = useMemo(() => recommendationsColumns(), []);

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
      filterPlaceholder="Buscar recomendaciones por nombre..."
      isLoading={isLoading}
      strikethroughCondition={(recommendation) => !recommendation.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <RecommendationsFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(recommendation) => {
        if (canView) {
          prefetch.recommendation(recommendation.id);
          router.push(`/recommendations/${recommendation.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/recommendations/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nueva recomendación
          </Button>
        ) : null
      }
    />
  );
}
