"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { SlidersHorizontalIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { cn } from "@/lib/utils";

import {
  type VariantAttributeResponse,
  variantAttributeDisplayName,
} from "../../_types/variant-attribute";
import { VariantAttributeStatusBadge } from "../variant-attribute-status-badge";
import { VariantAttributesTableActions } from "./variant-attributes-table-actions";

function VariantAttributeNameCell({
  attribute,
}: {
  attribute: VariantAttributeResponse;
}) {
  return (
    <div className="flex items-center gap-2 font-medium">
      <SlidersHorizontalIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/variant-attributes/${attribute.id}`}
        className={cn(
          "hover:underline",
          !attribute.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
      >
        {variantAttributeDisplayName(attribute)}
      </Link>
    </div>
  );
}

export function variantAttributesColumns(): ColumnDef<VariantAttributeResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorFn: (row) => variantAttributeDisplayName(row),
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <VariantAttributeNameCell attribute={row.original} />,
    },
    {
      id: "code",
      meta: { title: "Código" },
      accessorKey: "code",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Código" />
      ),
      cell: ({ row }) => (
        <span className="font-mono text-sm">{row.original.code}</span>
      ),
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => (
        <VariantAttributeStatusBadge isActive={row.original.isActive} />
      ),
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
    {
      id: "actions",
      enableHiding: false,
      enableSorting: false,
      cell: ({ row }) => (
        <div onPointerDown={(event) => event.stopPropagation()}>
          <VariantAttributesTableActions attribute={row.original} />
        </div>
      ),
    },
  ];
}
