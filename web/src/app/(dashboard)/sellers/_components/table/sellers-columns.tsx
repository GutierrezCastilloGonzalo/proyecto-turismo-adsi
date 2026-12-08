"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { UserRoundIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { SellerResponse } from "../../_types/seller";
import { SellerStatusBadge } from "../seller-status-badge";
import { SellersTableActions } from "./sellers-table-actions";

function SellerNameCell({ seller }: { seller: SellerResponse }) {
  const prefetch = useIntentPrefetch();
  return (
    <div className="flex items-center gap-2 font-medium">
      <UserRoundIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/sellers/${seller.id}`}
        className={cn(
          "hover:underline",
          !seller.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.seller(seller.id)}
        onFocus={() => prefetch.seller(seller.id)}
      >
        {seller.displayName}
      </Link>
    </div>
  );
}

export function sellersColumns(): ColumnDef<SellerResponse>[] {
  return [
    {
      id: "displayName",
      meta: { title: "Nombre" },
      accessorKey: "displayName",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <SellerNameCell seller={row.original} />,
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
      cell: ({ row }) => <SellerStatusBadge isActive={row.original.isActive} />,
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
          <SellersTableActions seller={row.original} />
        </div>
      ),
    },
  ];
}
