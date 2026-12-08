"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { accountPermissions } from "../../_constants/account-permissions";
import { useUsersList } from "../../_hooks/use-users-list";
import { usersColumns } from "./users-columns";
import { UsersFilters } from "./users-filters";

export function UsersDataTable() {
  const router = useRouter();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    accountPermissions.create.resource,
    accountPermissions.create.action,
  );
  const canView = canAccessPermission(
    accountPermissions.view.resource,
    accountPermissions.view.action,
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
  } = useUsersList();

  const columns = useMemo(() => usersColumns(), []);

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
      filterPlaceholder="Buscar usuarios..."
      isLoading={isLoading}
      strikethroughCondition={(user) => !user.isActive}
      serverPagination={serverPagination}
      columnVisibility={columnVisibility}
      onColumnVisibilityChange={onColumnVisibilityChange}
      externalFilterValue={searchTerm}
      onGlobalFilterChange={setSearch}
      filterGroupContent={
        <UsersFilters
          filters={filters}
          onIsActiveChange={(value) => updateFilter("isActive", value)}
        />
      }
      hasActiveFilters={filters.isActive !== undefined}
      onClearAll={clearFilters}
      onClickRow={(user) => {
        if (canView) {
          router.push(`/users/${user.id}`);
        }
      }}
      toolbarActions={
        canCreate ? (
          <Button nativeButton={false} render={<Link href="/users/new" />}>
            <PlusIcon data-icon="inline-start" />
            Nuevo usuario
          </Button>
        ) : null
      }
    />
  );
}
