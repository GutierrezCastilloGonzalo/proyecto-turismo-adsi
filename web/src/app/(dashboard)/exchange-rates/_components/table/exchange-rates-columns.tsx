"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { ArrowRightIcon, CalendarIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Badge } from "@/components/ui/badge";
import type { components } from "@/lib/api-types";
import { cn } from "@/lib/utils";

import { ExchangeRateStatusBadge } from "../exchange-rate-status-badge";
import { ExchangeRatesTableActions } from "./exchange-rates-table-actions";

type ExchangeRateItem = components["schemas"]["ExchangeRateResponse"];

function ExchangeRateDateCell({ item }: { item: ExchangeRateItem }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <CalendarIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/exchange-rates/${item.id}`}
        className={cn(
          "font-mono hover:underline",
          !item.isActive && "text-muted-foreground italic line-through",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.exchangeRate(item.id)}
        onFocus={() => prefetch.exchangeRate(item.id)}
      >
        {item.rateDate}
      </Link>
    </div>
  );
}

export function exchangeRatesColumns(): ColumnDef<ExchangeRateItem>[] {
  return [
    {
      id: "rateDate",
      meta: { title: "Fecha" },
      accessorKey: "rateDate",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Fecha de Vigencia"
        />
      ),
      cell: ({ row }) => <ExchangeRateDateCell item={row.original} />,
    },
    {
      id: "pair",
      meta: { title: "Par de Divisas" },
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Par de Divisas"
        />
      ),
      cell: ({ row }) => {
        const item = row.original;
        return (
          <div className="flex items-center gap-1.5 font-mono text-xs">
            <Badge variant="outline" className="font-semibold gap-1">
              <span>{item.baseCurrency || "USD"}</span>
              {item.baseCurrencySymbol ? (
                <span className="text-muted-foreground text-[10px]">
                  ({item.baseCurrencySymbol})
                </span>
              ) : null}
            </Badge>
            <ArrowRightIcon className="size-3 text-muted-foreground" />
            <Badge variant="outline" className="font-semibold gap-1">
              <span>{item.targetCurrency || "PEN"}</span>
              {item.targetCurrencySymbol ? (
                <span className="text-muted-foreground text-[10px]">
                  ({item.targetCurrencySymbol})
                </span>
              ) : null}
            </Badge>
          </div>
        );
      },
    },
    {
      id: "buyRate",
      meta: { title: "Compra" },
      accessorKey: "buyRate",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Precio Compra"
        />
      ),
      cell: ({ row }) => {
        const buyRate = Number(row.original.buyRate);
        return (
          <span className="font-mono font-medium text-foreground">
            {buyRate.toFixed(4)}
          </span>
        );
      },
    },
    {
      id: "sellRate",
      meta: { title: "Venta" },
      accessorKey: "sellRate",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Precio Venta"
        />
      ),
      cell: ({ row }) => {
        const sellRate = Number(row.original.sellRate);
        return (
          <span className="font-mono font-medium text-foreground">
            {sellRate.toFixed(4)}
          </span>
        );
      },
    },
    {
      id: "spread",
      meta: { title: "Spread" },
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Spread" />
      ),
      cell: ({ row }) => {
        const buy = Number(row.original.buyRate);
        const sell = Number(row.original.sellRate);
        const spread = sell - buy;
        return (
          <span className="font-mono text-xs text-muted-foreground">
            {spread.toFixed(4)}
          </span>
        );
      },
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => (
        <ExchangeRateStatusBadge isActive={row.original.isActive} />
      ),
    },
    {
      id: "createdAt",
      meta: { title: "Registrado" },
      accessorKey: "createdAt",
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Registrado"
        />
      ),
      cell: ({ row }) => {
        try {
          return (
            <span className="text-xs text-muted-foreground">
              {new Intl.DateTimeFormat("es-PE", {
                dateStyle: "medium",
                timeStyle: "short",
                timeZone: "America/Lima",
              }).format(new Date(row.original.createdAt))}
            </span>
          );
        } catch {
          return (
            <span className="text-xs text-muted-foreground">
              {row.original.createdAt}
            </span>
          );
        }
      },
    },
    {
      id: "actions",
      enableHiding: false,
      enableSorting: false,
      cell: ({ row }) => (
        <div onPointerDown={(event) => event.stopPropagation()}>
          <ExchangeRatesTableActions item={row.original} />
        </div>
      ),
    },
  ];
}
