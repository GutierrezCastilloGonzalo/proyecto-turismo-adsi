"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { CoinsIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { CurrencyResponse } from "../../_types/currency";
import { CurrencyStatusBadge } from "../currency-status-badge";
import { CurrenciesTableActions } from "./currencies-table-actions";

function CurrencyCodeCell({ currency }: { currency: CurrencyResponse }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <CoinsIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/exchange-rates/currencies/${currency.id}`}
        className={cn(
          "hover:underline",
          !currency.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.currency(currency.id)}
        onFocus={() => prefetch.currency(currency.id)}
      >
        {currency.code}
      </Link>
    </div>
  );
}

export function currenciesColumns(): ColumnDef<CurrencyResponse>[] {
  return [
    {
      id: "code",
      meta: { title: "Código" },
      accessorKey: "code",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Código" />
      ),
      cell: ({ row }) => <CurrencyCodeCell currency={row.original} />,
    },
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => (
        <span
          className={cn(
            !row.original.isActive && "text-muted-foreground italic",
          )}
        >
          {row.original.name}
        </span>
      ),
    },
    {
      id: "symbol",
      meta: { title: "Símbolo" },
      accessorKey: "symbol",
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Símbolo" />
      ),
      cell: ({ row }) => (
        <span className="font-mono text-sm">{row.original.symbol}</span>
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
        <CurrencyStatusBadge isActive={row.original.isActive} />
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
          <CurrenciesTableActions currency={row.original} />
        </div>
      ),
    },
  ];
}
