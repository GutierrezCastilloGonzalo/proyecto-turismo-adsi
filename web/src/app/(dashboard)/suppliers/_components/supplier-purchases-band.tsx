"use client";

import Link from "next/link";
import { useEffect, useState } from "react";

import { FormBand, FormLayout } from "@/components/layout/form-layout";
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
import { useAuthorization } from "@/hooks/use-authorization";
import {
  purchaseOrderPermissions,
  supplierPaymentPermissions,
} from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import { QueryError } from "../../billing/_components/query-error";
import { usePayables } from "../../payables/_hooks/use-payables";
import {
  PaymentStatusBadge,
  PurchaseOrderStatusBadge,
  PurchaseOrderWarningBadges,
} from "../../purchase-orders/_components/purchase-order-badges";
import {
  canReceivePayments,
  formatAmount,
  formatDueDate,
  isOverdue,
  PURCHASE_ORDER_STATUS_META,
} from "../../purchase-orders/_constants/purchase-order-display";
import { useSupplierPurchaseOrders } from "../_hooks/use-supplier-purchase-orders";

const PAGE_SIZE = 10;
const ALL = "all";

/** "Todas" y los cuatro estados, con las etiquetas del badge. */
const STATUS_OPTIONS: { value: string; label: string }[] = [
  { value: ALL, label: "Todas" },
  ...Object.entries(PURCHASE_ORDER_STATUS_META).map(([value, meta]) => ({
    value,
    label: meta.label,
  })),
];

type Props = {
  supplierId: string;
};

/**
 * Sección "Órdenes de compra/servicios" de la ficha del proveedor: cuánto se le
 * debe (por moneda) y
 * sus órdenes de compra. Pide `PurchaseOrder:ViewResource`; el saldo, además,
 * `SupplierPayment:ViewResource` (sale de cuentas por pagar).
 */
export function SupplierPurchasesBand({ supplierId }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canViewOrders = canAccessPermission(
    purchaseOrderPermissions.view.resource,
    purchaseOrderPermissions.view.action,
  );
  const canViewPayables = canAccessPermission(
    supplierPaymentPermissions.view.resource,
    supplierPaymentPermissions.view.action,
  );

  if (!canViewOrders) return null;

  return (
    <FormLayout className="mt-8">
      <FormBand
        title="Órdenes de compra/servicios"
        description="Lo que se le pidió a este proveedor, de lo más nuevo a lo más viejo. Una orden anulada no debe nada."
      >
        {canViewPayables ? (
          <SupplierBalanceDue supplierId={supplierId} />
        ) : null}
        <SupplierPurchaseOrdersTable supplierId={supplierId} />
      </FormBand>
    </FormLayout>
  );
}

/**
 * Saldo por moneda de las órdenes enviadas o confirmadas: los `totals` de
 * cuentas por pagar cubren todo el filtro, así que basta una página de 1.
 */
function SupplierBalanceDue({ supplierId }: Props) {
  const payables = usePayables({
    supplierId,
    currencyId: null,
    dueBefore: "",
    page: 1,
    pageSize: 1,
  });

  if (payables.isLoading && !payables.data) {
    return <Skeleton className="h-16 rounded-xl" />;
  }

  if (payables.isError) {
    return (
      <QueryError
        error={payables.error}
        onRetry={() => void payables.refetch()}
      />
    );
  }

  const totals = payables.data?.totals ?? [];

  return (
    <div className="space-y-2">
      <p className="text-xs font-medium text-muted-foreground">
        Saldo por pagar
      </p>
      {totals.length === 0 ? (
        <p className="text-sm text-muted-foreground">
          No se le debe nada a este proveedor.
        </p>
      ) : (
        <div className="flex flex-wrap gap-2">
          {totals.map((row) => (
            <div
              key={row.currencyId}
              className="rounded-xl border border-border/60 px-4 py-2"
            >
              <p className="text-xs text-muted-foreground">
                Saldo en {row.currencyCode} · {Number(row.orderCount)}{" "}
                {Number(row.orderCount) === 1 ? "orden" : "órdenes"}
              </p>
              <p className="text-lg font-semibold tabular-nums">
                {formatAmount(row.balance, row.currencyCode)}
              </p>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

function SupplierPurchaseOrdersTable({ supplierId }: Props) {
  const [status, setStatus] = useState<string>(ALL);
  const [page, setPage] = useState(1);

  const orders = useSupplierPurchaseOrders(supplierId, {
    status: status === ALL ? null : status,
    page,
    pageSize: PAGE_SIZE,
  });

  const items = orders.data?.items ?? [];
  const total = Number(orders.data?.total ?? 0);
  const lastPage = Math.max(1, Number(orders.data?.totalPages ?? 1));

  // Si al anular u otra mutación la lista se achica, la página actual puede
  // quedar fuera de rango: se baja a la última.
  useEffect(() => {
    if (orders.data && !orders.isPlaceholderData && page > lastPage) {
      setPage(lastPage);
    }
  }, [orders.data, orders.isPlaceholderData, page, lastPage]);

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-3">
        <Select
          items={STATUS_OPTIONS}
          value={status}
          onValueChange={(value) => {
            if (typeof value !== "string") return;
            setStatus(value);
            setPage(1);
          }}
        >
          <SelectTrigger
            className="w-44"
            aria-label="Filtrar órdenes de compra/servicios por estado"
          >
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {STATUS_OPTIONS.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                {option.label}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        {orders.data && !orders.isPlaceholderData ? (
          <span className="ml-auto text-sm text-muted-foreground">
            {total} {total === 1 ? "orden" : "órdenes"}
          </span>
        ) : null}
      </div>

      {orders.isLoading && !orders.data ? (
        <Skeleton className="h-48 rounded-xl" />
      ) : orders.isError ? (
        <QueryError
          error={orders.error}
          onRetry={() => void orders.refetch()}
        />
      ) : items.length === 0 && !orders.isPlaceholderData ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
          {status === ALL
            ? "Este proveedor todavía no tiene órdenes de compra/servicios. Se generan desde el itinerario de una reserva confirmada."
            : "No hay órdenes de compra/servicios en este estado."}
        </p>
      ) : (
        <div
          className={cn(
            "overflow-x-auto rounded-xl border border-border/60 transition-opacity",
            orders.isPlaceholderData && "opacity-60",
          )}
        >
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Orden</TableHead>
                <TableHead>Reserva</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead className="text-right">Pagado</TableHead>
                <TableHead className="text-right">Saldo</TableHead>
                <TableHead>Vence</TableHead>
                <TableHead>Avisos</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {items.map((order) => {
                const live = order.status !== "CANCELLED";
                const overdue =
                  canReceivePayments(order.status) &&
                  isOverdue(order.paymentDueDate, order.balance);
                return (
                  <TableRow key={order.id}>
                    <TableCell className="text-sm">
                      <Link
                        href={`/purchase-orders/${order.id}`}
                        className="font-mono underline underline-offset-2"
                      >
                        {order.code}
                      </Link>
                    </TableCell>
                    <TableCell className="text-sm">
                      <Link
                        href={`/bookings/${order.bookingId}?tab=purchases`}
                        className="font-mono text-muted-foreground underline underline-offset-2"
                      >
                        {order.bookingCode}
                      </Link>
                    </TableCell>
                    <TableCell>
                      <div className="flex flex-wrap items-center gap-1">
                        <PurchaseOrderStatusBadge status={order.status} />
                        {canReceivePayments(order.status) ||
                        Number(order.paidAmount) > 0 ? (
                          <PaymentStatusBadge status={order.paymentStatus} />
                        ) : null}
                      </div>
                    </TableCell>
                    <TableCell className="text-right text-sm tabular-nums">
                      {formatAmount(order.totalAmount, order.currencyCode)}
                    </TableCell>
                    <TableCell className="text-right text-sm text-muted-foreground tabular-nums">
                      {formatAmount(order.paidAmount)}
                    </TableCell>
                    <TableCell className="text-right text-sm font-semibold tabular-nums">
                      {formatAmount(order.balance, order.currencyCode)}
                    </TableCell>
                    <TableCell
                      className={cn(
                        "text-sm",
                        overdue ? "text-destructive" : "text-muted-foreground",
                      )}
                    >
                      {live ? formatDueDate(order.paymentDueDate) : "—"}
                      {overdue ? " · vencida" : ""}
                    </TableCell>
                    <TableCell>
                      <PurchaseOrderWarningBadges
                        bookingCancelled={order.bookingCancelled}
                        requiresSupplierRefund={order.requiresSupplierRefund}
                      />
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </div>
      )}

      {lastPage > 1 ? (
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
          <span className="text-sm text-muted-foreground">
            {page} de {lastPage}
          </span>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page >= lastPage || orders.isPlaceholderData}
            onClick={() => setPage((p) => p + 1)}
          >
            Siguiente
          </Button>
        </div>
      ) : null}
    </div>
  );
}
