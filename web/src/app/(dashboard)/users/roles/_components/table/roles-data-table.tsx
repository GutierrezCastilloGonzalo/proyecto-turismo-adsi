"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { rolePermissions } from "../../_constants/role-permissions";
import { useRolesList } from "../../_hooks/use-roles-list";
import { rolesColumns } from "./roles-columns";
import { RolesFilters } from "./roles-filters";

export function RolesDataTable() {
  const router = useRouter();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    rolePermissions.create.resource,
    rolePermissions.create.action,
  );
  const canView = canAccessPermission(
    rolePermissions.view.resource,
    rolePermissions.view.action,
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
  } = useRolesList();

  const columns = useMemo(() => rolesColumns(), []);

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
      filterPlaceholder="Buscar roles..."
      isLoading={isLoading}
      strikethroughCondition={(role) => !role.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <RolesFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(role) => {
        if (canView) {
          router.push(`/users/roles/${role.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/users/roles/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nuevo rol
          </Button>
        ) : null
      }
    />
  );
}
