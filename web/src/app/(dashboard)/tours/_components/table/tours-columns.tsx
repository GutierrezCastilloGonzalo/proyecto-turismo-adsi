"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { MapIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";
import type { TourResponse } from "../../_types/tour";
import { TourName } from "../tour-name";
import { TourStatusBadge } from "../tour-status-badge";
import { ToursTableActions } from "./tours-table-actions";

function TourNameCell({ tour }: { tour: TourResponse }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <MapIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/tours/${tour.id}`}
        className={cn(
          "hover:underline",
          !tour.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.tour(tour.id)}
        onFocus={() => prefetch.tour(tour.id)}
      >
        <TourName tour={tour} />
      </Link>
    </div>
  );
}

export function toursColumns(): ColumnDef<TourResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <TourNameCell tour={row.original} />,
    },
    {
      id: "description",
      meta: { title: "Descripción" },
      accessorKey: "description",
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Descripción"
        />
      ),
      cell: ({ row }) => {
        const description = row.original.description?.trim();
        if (!description) {
          return <span className="text-muted-foreground">—</span>;
        }
        return (
          <span
            className={cn(
              "line-clamp-2 max-w-md text-sm",
              !row.original.isActive && "text-muted-foreground italic",
            )}
            title={description}
          >
            {description}
          </span>
        );
      },
    },
    {
      id: "days",
      meta: { title: "Días" },
      accessorKey: "days",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Días" />
      ),
      cell: ({ row }) => (
        <span className="tabular-nums">{Number(row.original.days)}</span>
      ),
    },
    {
      id: "nights",
      meta: { title: "Noches" },
      accessorKey: "nights",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Noches" />
      ),
      cell: ({ row }) => (
        <span className="tabular-nums">{Number(row.original.nights)}</span>
      ),
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <TourStatusBadge isActive={row.original.isActive} />,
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
          <ToursTableActions tour={row.original} />
        </div>
      ),
    },
  ];
}
