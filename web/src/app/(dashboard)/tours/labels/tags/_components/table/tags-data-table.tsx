"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { tagPermissions } from "../../_constants/tag-permissions";
import { useTagsList } from "../../_hooks/use-tags-list";
import { tagsColumns } from "./tags-columns";
import { TagsFilters } from "./tags-filters";

export function TagsDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    tagPermissions.create.resource,
    tagPermissions.create.action,
  );
  const canView = canAccessPermission(
    tagPermissions.view.resource,
    tagPermissions.view.action,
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
  } = useTagsList();

  const columns = useMemo(() => tagsColumns(), []);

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
      filterPlaceholder="Buscar palabras clave por nombre..."
      isLoading={isLoading}
      strikethroughCondition={(tag) => !tag.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <TagsFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(tag) => {
        if (canView) {
          prefetch.tag(tag.id);
          router.push(`/tours/labels/tags/${tag.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/tours/labels/tags/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nueva palabra clave
          </Button>
        ) : null
      }
    />
  );
}
