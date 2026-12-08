"use client";

import { useMemo, useState } from "react";

import { DataTable } from "@/components/data-table/data-table";
import type { components } from "@/lib/api-types";

import { useIncidentsList } from "../../_hooks/use-incidents-list";
import { ChangeIncidentStatusDialog } from "../change-incident-status-dialog";
import { incidentsColumns } from "./incidents-columns";
import { IncidentsFilters } from "./incidents-filters";

type IncidentResponse = components["schemas"]["IncidentResponse"];

type Props = {
  canManage: boolean;
};

export function IncidentsDataTable({ canManage }: Props) {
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
    columnVisibility,
    onColumnVisibilityChange,
    isLoading,
  } = useIncidentsList();

  const [selected, setSelected] = useState<IncidentResponse | null>(null);
  const columns = useMemo(() => incidentsColumns(), []);
  const serverPagination = useMemo(
    () => ({
      pageIndex: page - 1,
      pageSize: size,
      pageCount: Math.max(1, totalPages),
      total,
      onPaginationChange: (pageIndex: number, pageSize: number) => {
        setPagination({ newPage: pageIndex + 1, newSize: pageSize });
      },
    }),
    [page, size, total, totalPages, setPagination],
  );

  return (
    <>
      <DataTable
        columns={columns}
        data={items}
        filterPlaceholder="Buscar por reserva o descripción..."
        isLoading={isLoading}
        serverPagination={serverPagination}
        columnVisibility={columnVisibility}
        onColumnVisibilityChange={onColumnVisibilityChange}
        externalFilterValue={searchTerm}
        onGlobalFilterChange={setSearch}
        filterGroupContent={
          <IncidentsFilters
            filters={filters}
            onStatusChange={(value) => updateFilter("status", value)}
          />
        }
        hasActiveFilters={filters.status !== undefined}
        onClearAll={clearFilters}
        onClickRow={(incident) => {
          if (canManage) setSelected(incident);
        }}
      />

      <ChangeIncidentStatusDialog
        incident={selected}
        onOpenChange={(open) => {
          if (!open) setSelected(null);
        }}
      />
    </>
  );
}
