"use client";

import Link from "next/link";
import { useEffect, useState } from "react";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { components } from "@/lib/api-types";

import { QueryError } from "../../billing/_components/query-error";
import {
  PurchaseOrderStatusBadge,
  PurchaseOrderWarningBadges,
} from "../../purchase-orders/_components/purchase-order-badges";
import {
  formatAmount,
  formatDueDate,
  isOverdue,
} from "../../purchase-orders/_constants/purchase-order-display";
import { useSuppliersSearch } from "../../suppliers/_hooks/use-suppliers-search";
import { usePurchaseOrdersList } from "../_hooks/use-payables";

type PurchaseOrderSummary =
  components["schemas"]["PurchaseOrderSummaryResponse"];

const PAGE_SIZE = 20;

const STATUS_OPTIONS = [
  { value: "", label: "Todos los estados" },
  { value: "DRAFT", label: "Borrador" },
  { value: "SENT", label: "Enviada" },
  { value: "CONFIRMED", label: "Confirmada" },
  { value: "CANCELLED", label: "Anulada" },
] as const;

export function PurchaseOrdersTab({
  canViewSuppliers,
}: {
  canViewSuppliers: boolean;
}) {
  const [supplierId, setSupplierId] = useState<string | null>(null);
  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);

  const suppliers = useSuppliersSearch({ enabled: canViewSuppliers });

  const orders = usePurchaseOrdersList({
    supplierId,
    status,
    page,
    pageSize: PAGE_SIZE,
  });

  const items = (orders.data?.items ?? []) as PurchaseOrderSummary[];
  const total = Number(orders.data?.total ?? 0);
  const lastPage = Math.max(1, Math.ceil(total / PAGE_SIZE));

  useEffect(() => {
    if (orders.data && page > lastPage) setPage(lastPage);
  }, [orders.data, page, lastPage]);

  const hasFilters = Boolean(supplierId || status);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        {canViewSuppliers ? (
          <div className="w-60 space-y-1">
            <span className="text-xs text-muted-foreground">Proveedor</span>
            <AsyncSearchPicker
              value={supplierId}
              onValueChange={(id) => {
                setSupplierId(id);
                setPage(1);
              }}
              items={suppliers.items}
              onSearchChange={suppliers.onSearchChange}
              onLoadMore={() => void suppliers.fetchNextPage()}
              hasNextPage={suppliers.hasNextPage}
              isLoading={suppliers.isLoading}
              isFetchingNextPage={suppliers.isFetchingNextPage}
              placeholder="Todos los proveedores"
              allowClear
            />
          </div>
        ) : null}

        <div className="w-48 space-y-1">
          <span className="text-xs text-muted-foreground">Estado</span>
          <Select
            value={status}
            onValueChange={(val) => {
              setStatus(val ?? "");
              setPage(1);
            }}
          >
            <SelectTrigger className="w-full">
              <SelectValue placeholder="Todos los estados" />
            </SelectTrigger>
            <SelectContent>
              {STATUS_OPTIONS.map((opt) => (
                <SelectItem key={opt.value || "all"} value={opt.value}>
                  {opt.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {hasFilters ? (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={() => {
              setSupplierId(null);
              setStatus("");
              setPage(1);
            }}
          >
            Limpiar filtros
          </Button>
        ) : null}

        <span className="ml-auto text-sm text-muted-foreground">
          {total} {total === 1 ? "orden" : "órdenes"}
        </span>
      </div>

      {orders.isLoading && !orders.data ? (
        <Skeleton className="h-64 rounded-xl" />
      ) : orders.isError ? (
        <QueryError
          error={orders.error}
          onRetry={() => void orders.refetch()}
        />
      ) : items.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
          {hasFilters
            ? "No hay órdenes de compra para este filtro."
            : "Todavía no hay órdenes de compra registradas."}
        </p>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-border/60">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Orden</TableHead>
                <TableHead>Reserva</TableHead>
                <TableHead>Proveedor</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead>Vence</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead className="text-right">Pagado</TableHead>
                <TableHead className="text-right">Saldo</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {items.map((item) => {
                const overdue = isOverdue(item.paymentDueDate, item.balance);
                return (
                  <TableRow key={item.id}>
                    <TableCell className="text-sm">
                      <Link
                        href={`/purchase-orders/${item.id}`}
                        className="font-mono underline underline-offset-2"
                      >
                        {item.code}
                      </Link>
                    </TableCell>
                    <TableCell className="text-sm">
                      <Link
                        href={`/bookings/${item.bookingId}?tab=purchases`}
                        className="font-mono underline underline-offset-2"
                      >
                        {item.bookingCode}
                      </Link>
                    </TableCell>
                    <TableCell className="text-sm">
                      {item.supplierName}
                    </TableCell>
                    <TableCell className="space-y-1">
                      <PurchaseOrderStatusBadge status={item.status} />
                      <PurchaseOrderWarningBadges
                        bookingCancelled={item.bookingCancelled}
                        requiresSupplierRefund={item.requiresSupplierRefund}
                      />
                    </TableCell>
                    <TableCell className="text-sm whitespace-nowrap">
                      <span>{formatDueDate(item.paymentDueDate)}</span>
                      {overdue ? (
                        <span className="ml-1.5 text-xs font-medium text-destructive">
                          Vencida
                        </span>
                      ) : null}
                    </TableCell>
                    <TableCell className="text-right font-mono text-sm tabular-nums">
                      {formatAmount(item.totalAmount, item.currencyCode)}
                    </TableCell>
                    <TableCell className="text-right font-mono text-sm tabular-nums text-muted-foreground">
                      {formatAmount(item.paidAmount, item.currencyCode)}
                    </TableCell>
                    <TableCell className="text-right font-mono text-sm font-medium tabular-nums">
                      {formatAmount(item.balance, item.currencyCode)}
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </div>
      )}

      {total > PAGE_SIZE ? (
        <div className="flex items-center justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => p - 1)}
          >
            Anterior
          </Button>
          <span className="text-xs text-muted-foreground tabular-nums">
            {page} / {lastPage}
          </span>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page >= lastPage}
            onClick={() => setPage((p) => p + 1)}
          >
            Siguiente
          </Button>
        </div>
      ) : null}
    </div>
  );
}
