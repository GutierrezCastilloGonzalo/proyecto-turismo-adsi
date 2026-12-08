"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { MapPinIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { DestinationResponse } from "../../_types/destination";
import { DestinationName } from "../destination-name";
import { DestinationStatusBadge } from "../destination-status-badge";
import { DestinationsTableActions } from "./destinations-table-actions";

function DestinationNameCell({
  destination,
}: {
  destination: DestinationResponse;
}) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <MapPinIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/tours/labels/destinations/${destination.id}`}
        className={cn(
          "hover:underline",
          !destination.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.destination(destination.id)}
        onFocus={() => prefetch.destination(destination.id)}
      >
        <DestinationName destination={destination} />
      </Link>
    </div>
  );
}

export function destinationsColumns(): ColumnDef<DestinationResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <DestinationNameCell destination={row.original} />,
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => (
        <DestinationStatusBadge isActive={row.original.isActive} />
      ),
    },
    {
      id: "createdAt",
      meta: { title: "Creado" },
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
    {
      id: "actions",
      enableHiding: false,
      enableSorting: false,
      cell: ({ row }) => (
        <div onPointerDown={(event) => event.stopPropagation()}>
          <DestinationsTableActions destination={row.original} />
        </div>
      ),
    },
  ];
}
