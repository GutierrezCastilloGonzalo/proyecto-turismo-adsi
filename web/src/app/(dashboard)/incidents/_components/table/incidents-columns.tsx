"use client";

import type { ColumnDef } from "@tanstack/react-table";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import type { components } from "@/lib/api-types";
import { formatInLocal } from "@/lib/date";

import { IncidentStatusBadge } from "../incident-status-badge";

type IncidentResponse = components["schemas"]["IncidentResponse"];

const TYPE_LABEL: Record<string, string> = {
  TransportDelay: "Retraso de transporte",
  NoShow: "No-show",
  HotelComplaint: "Queja de hotel",
  Weather: "Clima",
  Other: "Otro",
};

export function incidentsColumns(): ColumnDef<IncidentResponse>[] {
  return [
    {
      id: "incidentDate",
      meta: { title: "Fecha" },
      accessorKey: "incidentDate",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Fecha" />
      ),
      cell: ({ row }) => formatInLocal(row.original.incidentDate, "d MMM yyyy"),
    },
    {
      id: "bookingCode",
      meta: { title: "Reserva" },
      accessorKey: "bookingCode",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Reserva" />
      ),
      cell: ({ row }) => (
        <span className="font-medium">{row.original.bookingCode}</span>
      ),
    },
    {
      id: "incidentType",
      meta: { title: "Tipo" },
      accessorKey: "incidentType",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Tipo" />
      ),
      cell: ({ row }) =>
        TYPE_LABEL[row.original.incidentType] ?? row.original.incidentType,
    },
    {
      id: "description",
      meta: { title: "Descripción", hideBelowMd: true },
      accessorKey: "description",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Descripción"
        />
      ),
      cell: ({ row }) => (
        <span className="line-clamp-1 max-w-80 text-muted-foreground">
          {row.original.description}
        </span>
      ),
    },
    {
      id: "incidentCost",
      meta: { title: "Costo", hideBelowMd: true },
      accessorKey: "incidentCost",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Costo" />
      ),
      cell: ({ row }) =>
        row.original.incidentCost !== null ? (
          <span className="tabular-nums">
            {Number(row.original.incidentCost).toFixed(2)}{" "}
            {row.original.currency}
          </span>
        ) : (
          <span className="text-muted-foreground">—</span>
        ),
    },
    {
      id: "status",
      meta: { title: "Estado" },
      accessorKey: "status",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <IncidentStatusBadge status={row.original.status} />,
    },
  ];
}
