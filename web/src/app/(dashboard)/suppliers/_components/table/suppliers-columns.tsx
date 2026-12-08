"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { TruckIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { SupplierResponse } from "../../_types/supplier";
import { SupplierStatusBadge } from "../supplier-status-badge";
import { SuppliersTableActions } from "./suppliers-table-actions";

function SupplierNameCell({ supplier }: { supplier: SupplierResponse }) {
  const prefetch = useIntentPrefetch();
  return (
    <div className="flex items-center gap-2 font-medium">
      <TruckIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/suppliers/${supplier.id}`}
        className={cn(
          "hover:underline",
          !supplier.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.supplier(supplier.id)}
        onFocus={() => prefetch.supplier(supplier.id)}
      >
        {supplier.businessName}
      </Link>
    </div>
  );
}

export function suppliersColumns(): ColumnDef<SupplierResponse>[] {
  return [
    {
      id: "businessName",
      meta: { title: "Razón social" },
      accessorKey: "businessName",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Razón social"
        />
      ),
      cell: ({ row }) => <SupplierNameCell supplier={row.original} />,
    },
    {
      id: "categoryName",
      meta: { title: "Categoría" },
      accessorKey: "categoryName",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Categoría"
        />
      ),
      cell: ({ row }) => (
        <div className="flex items-center gap-2">
          {row.original.categoryColorHex ? (
            <span
              className="size-3 rounded-full border"
              style={{ backgroundColor: row.original.categoryColorHex }}
              aria-hidden="true"
            />
          ) : null}
          <span>{row.original.categoryName}</span>
        </div>
      ),
    },
    {
      id: "documentNumber",
      meta: { title: "Documento", hideBelowMd: true },
      accessorKey: "documentNumber",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Documento"
        />
      ),
      cell: ({ row }) =>
        row.original.documentNumber ? (
          <span className="font-mono text-sm">
            {row.original.documentType} {row.original.documentNumber}
          </span>
        ) : (
          <span className="text-muted-foreground">—</span>
        ),
    },
    {
      id: "email",
      meta: { title: "Correo", hideBelowMd: true },
      accessorKey: "email",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Correo" />
      ),
      cell: ({ row }) =>
        row.original.email ?? <span className="text-muted-foreground">—</span>,
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => (
        <SupplierStatusBadge isActive={row.original.isActive} />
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
          <SuppliersTableActions supplier={row.original} />
        </div>
      ),
    },
  ];
}
