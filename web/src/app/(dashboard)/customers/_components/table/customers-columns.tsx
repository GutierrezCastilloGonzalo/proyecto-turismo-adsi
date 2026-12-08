"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { HandshakeIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { CustomerResponse } from "../../_types/customer";
import { CustomerStatusBadge } from "../customer-status-badge";
import { CustomersTableActions } from "./customers-table-actions";

function CustomerNameCell({ customer }: { customer: CustomerResponse }) {
  const prefetch = useIntentPrefetch();
  return (
    <div className="flex items-center gap-2 font-medium">
      <HandshakeIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/customers/${customer.id}`}
        className={cn(
          "hover:underline",
          !customer.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.customer(customer.id)}
        onFocus={() => prefetch.customer(customer.id)}
      >
        {customer.displayName}
      </Link>
    </div>
  );
}

export function customersColumns(): ColumnDef<CustomerResponse>[] {
  return [
    {
      id: "displayName",
      meta: { title: "Nombre" },
      accessorKey: "displayName",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <CustomerNameCell customer={row.original} />,
    },
    {
      id: "languageName",
      meta: { title: "Idioma" },
      accessorKey: "languageName",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Idioma" />
      ),
      cell: ({ row }) => (
        <span>
          {row.original.languageName} ({row.original.languageCode})
        </span>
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
        <CustomerStatusBadge isActive={row.original.isActive} />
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
          <CustomersTableActions customer={row.original} />
        </div>
      ),
    },
  ];
}
