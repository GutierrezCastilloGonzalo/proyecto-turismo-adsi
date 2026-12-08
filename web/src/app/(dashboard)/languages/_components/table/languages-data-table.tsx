"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { languagePermissions } from "../../_constants/language-permissions";
import { useLanguagesList } from "../../_hooks/use-languages-list";
import { languagesColumns } from "./languages-columns";
import { LanguagesFilters } from "./languages-filters";

export function LanguagesDataTable() {
  const router = useRouter();
  const prefetch = useIntentPrefetch();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    languagePermissions.create.resource,
    languagePermissions.create.action,
  );
  const canView = canAccessPermission(
    languagePermissions.view.resource,
    languagePermissions.view.action,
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
  } = useLanguagesList();

  // El listado ya trae isDefault por fila: no hace falta pedirlo aparte al backend.
  const currentDefault = useMemo(
    () => items.find((language) => language.isDefault) ?? null,
    [items],
  );

  const columns = useMemo(
    () => languagesColumns(currentDefault),
    [currentDefault],
  );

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
      filterPlaceholder="Buscar idiomas..."
      isLoading={isLoading}
      strikethroughCondition={(language) => !language.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <LanguagesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(language) => {
        if (canView) {
          prefetch.language(language.id);
          router.push(`/languages/${language.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/languages/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nuevo idioma
          </Button>
        ) : null
      }
    />
  );
}
