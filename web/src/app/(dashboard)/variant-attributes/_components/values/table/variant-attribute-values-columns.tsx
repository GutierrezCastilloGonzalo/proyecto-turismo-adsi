"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { TagIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { cn } from "@/lib/utils";

import type { VariantAttributeValueResponse } from "../../../_types/variant-attribute";
import { VariantAttributeStatusBadge } from "../../variant-attribute-status-badge";
import { VariantAttributeValuesTableActions } from "./variant-attribute-values-table-actions";

function ValueNameCell({ value }: { value: VariantAttributeValueResponse }) {
  return (
    <div className="flex items-center gap-2 font-medium">
      <TagIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/variant-attributes/${value.variantAttributeId}/values/${value.id}`}
        className={cn(
          "hover:underline",
          !value.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
      >
        {value.name ?? value.code}
      </Link>
    </div>
  );
}

export function variantAttributeValuesColumns(): ColumnDef<VariantAttributeValueResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorFn: (row) => row.name ?? row.code,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <ValueNameCell value={row.original} />,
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
          <VariantAttributeValuesTableActions value={row.original} />
        </div>
      ),
    },
  ];
}
