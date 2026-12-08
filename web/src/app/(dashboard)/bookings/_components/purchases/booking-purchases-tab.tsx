"use client";

import { ChevronRightIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

import { QueryError } from "../../../billing/_components/query-error";
import {
  PaymentStatusBadge,
  PurchaseOrderStatusBadge,
  PurchaseOrderWarningBadges,
} from "../../../purchase-orders/_components/purchase-order-badges";
import {
  canReceivePayments,
  formatAmount,
  formatDueDate,
} from "../../../purchase-orders/_constants/purchase-order-display";
import { useBookingPurchaseOrders } from "../../_hooks/use-itinerary-purchases";

type Props = {
  bookingId: string;
  /** Para explicar por qué no hay órdenes: sólo se compra de una reserva confirmada. */
  bookingStatus: string;
};

/**
 * Las órdenes de compra de la reserva, también las anuladas (una anulada con
 * pagos es una devolución pendiente). El detalle, las transiciones y los pagos
 * viven en la página de la orden.
 */
export function BookingPurchasesTab({ bookingId, bookingStatus }: Props) {
  const orders = useBookingPurchaseOrders(bookingId, true);

  if (orders.isLoading) {
    return <Skeleton className="h-48 rounded-xl" />;
  }

  if (orders.isError) {
    return (
      <QueryError
        error={orders.error}
        onRetry={() => {
          void orders.refetch();
        }}
      />
    );
  }

  const items = orders.data ?? [];

  if (items.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
        {bookingStatus === "CONFIRMED"
          ? "Todavía no hay órdenes de compra. Se generan desde la pestaña Itinerario."
          : "Todavía no hay órdenes de compra. Se generan desde el itinerario cuando la reserva está confirmada."}
      </p>
    );
  }

  return (
    <div className="overflow-x-auto rounded-xl border border-border/60">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Orden</TableHead>
            <TableHead>Proveedor</TableHead>
            <TableHead>Estado</TableHead>
            <TableHead className="text-right">Total</TableHead>
            <TableHead className="text-right">Pagado</TableHead>
            <TableHead className="text-right">Saldo</TableHead>
            <TableHead className="w-10">
              <span className="sr-only">Ver</span>
            </TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((order) => (
            <TableRow key={order.id}>
              <TableCell className="text-sm">
                <Link
                  href={`/purchase-orders/${order.id}`}
                  className="font-mono underline underline-offset-2"
                >
                  {order.code}
                </Link>
                <span className="block text-xs text-muted-foreground">
                  {order.status === "CANCELLED"
                    ? "Anulada"
                    : `Vence: ${formatDueDate(order.paymentDueDate)}`}
                </span>
              </TableCell>
              <TableCell className="text-sm">
                {order.supplierName ?? "—"}
              </TableCell>
              <TableCell>
                <div className="flex flex-wrap items-center gap-1">
                  <PurchaseOrderStatusBadge status={order.status} />
                  {canReceivePayments(order.status) ||
                  Number(order.paidAmount) > 0 ? (
                    <PaymentStatusBadge status={order.paymentStatus} />
                  ) : null}
                  <PurchaseOrderWarningBadges
                    bookingCancelled={order.bookingCancelled}
                    requiresSupplierRefund={order.requiresSupplierRefund}
                  />
                </div>
              </TableCell>
              <TableCell className="text-right text-sm tabular-nums">
                {formatAmount(order.totalAmount, order.currencyCode)}
              </TableCell>
              <TableCell className="text-right text-sm text-muted-foreground tabular-nums">
                {formatAmount(order.paidAmount)}
              </TableCell>
              <TableCell className="text-right text-sm font-semibold tabular-nums">
                {formatAmount(order.balance)}
              </TableCell>
              <TableCell>
                <Button
                  variant="ghost"
                  size="icon-xs"
                  nativeButton={false}
                  render={<Link href={`/purchase-orders/${order.id}`} />}
                  aria-label={`Ver la orden ${order.code}`}
                >
                  <ChevronRightIcon />
                </Button>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
