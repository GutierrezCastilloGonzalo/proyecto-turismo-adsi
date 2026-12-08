"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { useMemo, useState } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { Badge } from "@/components/ui/badge";
import type { components } from "@/lib/api-types";

import { useExchangeRateSyncRuns } from "../../_hooks/use-exchange-rate-sync";

type SyncRun = components["schemas"]["ExchangeRateSyncRunResponse"];

const STATUS_LABEL: Record<string, string> = {
  Running: "En curso",
  PreviewReady: "Preview listo",
  Applied: "Aplicada",
  Failed: "Falló",
};

function formatDateTime(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", {
      dateStyle: "medium",
      timeStyle: "short",
      timeZone: "America/Lima",
    }).format(new Date(value));
  } catch {
    return value;
  }
}

function formatDate(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", {
      dateStyle: "medium",
      timeZone: "America/Lima",
    }).format(new Date(`${value}T00:00:00`));
  } catch {
    return value;
  }
}

const columns: ColumnDef<SyncRun>[] = [
  {
    id: "startedAt",
    meta: { title: "Fecha" },
    accessorKey: "startedAt",
    header: ({ column, table }) => (
      <DataTableColumnHeader column={column} table={table} title="Fecha" />
    ),
    cell: ({ row }) => formatDateTime(row.original.startedAt),
  },
  {
    id: "range",
    meta: { title: "Rango" },
    header: ({ column, table }) => (
      <DataTableColumnHeader column={column} table={table} title="Rango" />
    ),
    cell: ({ row }) =>
      `${formatDate(row.original.fromDate)} — ${formatDate(row.original.toDate)}`,
  },
  {
    id: "mode",
    meta: { title: "Modo" },
    accessorKey: "mode",
    header: ({ column, table }) => (
      <DataTableColumnHeader column={column} table={table} title="Modo" />
    ),
    cell: ({ row }) => (row.original.mode === "Apply" ? "Aplicar" : "Preview"),
  },
  {
    id: "status",
    meta: { title: "Estado" },
    accessorKey: "status",
    header: ({ column, table }) => (
      <DataTableColumnHeader column={column} table={table} title="Estado" />
    ),
    cell: ({ row }) => {
      const status = row.original.status;
      const variant =
        status === "Applied"
          ? "default"
          : status === "Failed"
            ? "destructive"
            : "secondary";
      return <Badge variant={variant}>{STATUS_LABEL[status] ?? status}</Badge>;
    },
  },
  {
    id: "summary",
    meta: { title: "Resumen" },
    cell: ({ row }) => {
      const run = row.original;
      if (run.status === "Failed") {
        return (
          <span className="text-xs text-destructive">
            {run.errorSummary ?? "Error desconocido"}
          </span>
        );
      }
      return (
        <span className="text-xs text-muted-foreground">
          +{run.createdCount} · ~{run.updatedCount} · sin cambios{" "}
          {run.unchangedCount}
        </span>
      );
    },
  },
];

export function ExchangeRateSyncHistory() {
  const [page, setPage] = useState(1);
  const pageSize = 5;
  const { data, isLoading } = useExchangeRateSyncRuns(page, pageSize);

  const items = useMemo(() => data?.items ?? [], [data?.items]);

  return (
    <DataTable
      className="mt-4"
      toolbarVisible={false}
      columns={columns}
      data={items}
      isLoading={isLoading}
      loadingRowsCount={4}
      serverPagination={{
        pageIndex: page - 1,
        pageSize,
        pageCount: Math.max(1, Number(data?.totalPages ?? 1)),
        total: Number(data?.total ?? 0),
        onPaginationChange: (pageIndex) => setPage(pageIndex + 1),
      }}
    />
  );
}
