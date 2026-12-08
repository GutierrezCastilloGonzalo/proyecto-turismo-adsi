"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { LuggageIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import type { BookingResponse } from "../../_types/booking";
import { BookingStatusBadge } from "../booking-status-badge";

function BookingCodeCell({ booking }: { booking: BookingResponse }) {
  const prefetch = useIntentPrefetch();
  return (
    <div className="flex items-center gap-2 font-medium">
      <LuggageIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/bookings/${booking.id}`}
        className="font-mono text-sm hover:underline"
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.booking(booking.id)}
        onFocus={() => prefetch.booking(booking.id)}
      >
        {booking.code}
      </Link>
    </div>
  );
}

export function bookingsColumns(): ColumnDef<BookingResponse>[] {
  return [
    {
      id: "code",
      meta: { title: "Código" },
      accessorKey: "code",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Código" />
      ),
      cell: ({ row }) => <BookingCodeCell booking={row.original} />,
    },
    {
      id: "name",
      meta: { title: "Paquete" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Paquete" />
      ),
      cell: ({ row }) => (
        <span className="line-clamp-2 max-w-md" title={row.original.name}>
          {row.original.name}
        </span>
      ),
    },
    {
      id: "customerName",
      meta: { title: "Cliente", hideBelowMd: true },
      accessorKey: "customerName",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Cliente" />
      ),
      cell: ({ row }) =>
        row.original.customerName ?? (
          <span className="text-muted-foreground">—</span>
        ),
    },
    {
      id: "travelDate",
      meta: { title: "Fecha de viaje", hideBelowMd: true },
      accessorKey: "travelDate",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Fecha de viaje"
        />
      ),
      cell: ({ row }) => {
        const date = row.original.travelDate;
        if (!date)
          return <span className="text-muted-foreground">Por definir</span>;
        try {
          return new Intl.DateTimeFormat("es-PE", {
            dateStyle: "medium",
          }).format(new Date(date));
        } catch {
          return date;
        }
      },
    },
    {
      id: "totalAmount",
      meta: { title: "Total" },
      accessorKey: "totalAmount",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Total" />
      ),
      cell: ({ row }) =>
        `${Number(row.original.totalAmount).toFixed(2)} ${row.original.mainCurrency}`,
    },
    {
      id: "status",
      meta: { title: "Estado" },
      accessorKey: "status",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <BookingStatusBadge status={row.original.status} />,
    },
    {
      id: "createdAt",
      meta: { title: "Creado", hideBelowMd: true },
      accessorKey: "createdAt",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Creado" />
      ),
      cell: ({ row }) => {
        try {
          return new Intl.DateTimeFormat("es-PE", {
            dateStyle: "medium",
          }).format(new Date(row.original.createdAt));
        } catch {
          return row.original.createdAt;
        }
      },
    },
  ];
}
