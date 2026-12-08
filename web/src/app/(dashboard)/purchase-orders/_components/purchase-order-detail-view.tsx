"use client";

import { AlertTriangleIcon } from "lucide-react";
import Link from "next/link";
import type { ReactNode } from "react";

import {
  FormBand,
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";
import { formatInLocal } from "@/lib/date";
import { purchaseOrderPermissions } from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import { QueryError } from "../../billing/_components/query-error";
import { BookingsUnauthorized } from "../../bookings/_components/bookings-unauthorized";
import { supplierPermissions } from "../../suppliers/_constants/supplier-permissions";
import {
  canReceivePayments,
  formatAmount,
  formatDueDate,
  isOverdue,
} from "../_constants/purchase-order-display";
import {
  type PurchaseOrderResponse,
  usePurchaseOrder,
} from "../_hooks/use-purchase-order";
import { PurchaseOrderActions } from "./purchase-order-actions";
import {
  PaymentStatusBadge,
  PurchaseOrderStatusBadge,
} from "./purchase-order-badges";
import { PurchaseOrderLinesTable } from "./purchase-order-lines-table";
import { SupplierPaymentsSection } from "./supplier-payments-section";

type Props = { orderId: string };

const HEADING = "Orden de compra";

export function PurchaseOrderDetailView({ orderId }: Props) {
  return (
    <QueryPageErrorBoundary label="la orden de compra">
      <PurchaseOrderDetailBody orderId={orderId} />
    </QueryPageErrorBoundary>
  );
}

function PurchaseOrderDetailBody({ orderId }: Props) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canView = canAccessPermission(
    purchaseOrderPermissions.view.resource,
    purchaseOrderPermissions.view.action,
  );
  const canViewSupplier = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );
  const query = usePurchaseOrder(orderId, canView);
  const order = query.data;

  // No hay listado de órdenes: la miga lleva a la reserva de la orden, directo
  // a su pestaña Compras (`?tab=purchases`, la lee la ficha de la reserva).
  useBreadcrumbOverride({
    pattern: "/purchase-orders/[orderId]",
    label: "Reservas",
    url: "/bookings",
    type: "replace-from-segment",
    fromSegmentIndex: 0,
    append: [
      {
        title: order?.bookingCode ?? "Reserva",
        url: order ? `/bookings/${order.bookingId}?tab=purchases` : undefined,
      },
      { title: order?.code ?? "…" },
    ],
  });

  if (authLoading || (canView && query.isLoading)) {
    return (
      <PageContainer isLoading pageTitle={HEADING}>
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle={HEADING}>
        <BookingsUnauthorized description="Necesitas el permiso PurchaseOrder:ViewResource para ver esta orden de compra." />
      </PageContainer>
    );
  }

  if (query.isError && (query.error as { status?: number })?.status === 404) {
    return (
      <PageContainer pageTitle={HEADING}>
        <div className="flex flex-col items-center justify-center gap-3 rounded-xl border border-dashed px-6 py-12 text-center">
          <p className="text-sm text-muted-foreground">
            La orden de compra no existe
          </p>
          <Link
            href="/bookings"
            className="text-sm underline underline-offset-2"
          >
            Volver a reservas
          </Link>
        </div>
      </PageContainer>
    );
  }

  if (query.isError || !order) {
    return (
      <PageContainer pageTitle={HEADING}>
        <QueryError
          error={query.error}
          onRetry={() => {
            void query.refetch();
          }}
        />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          <span className="font-mono">{order.code}</span>
          <PurchaseOrderStatusBadge status={order.status} />
        </span>
      }
      pageDescription={
        <span className="flex flex-wrap items-center gap-x-2">
          <span>{order.supplierName ?? "Proveedor"}</span>
          <span>
            · Reserva{" "}
            <Link
              href={`/bookings/${order.bookingId}?tab=purchases`}
              className="font-mono underline underline-offset-2"
            >
              {order.bookingCode ?? "ver reserva"}
            </Link>
          </span>
        </span>
      }
      pageHeaderAction={<PurchaseOrderActions order={order} />}
    >
      <div className="space-y-6">
        <PurchaseOrderAlerts order={order} />

        <FormLayout>
          <FormRow>
            <FormSection title="Montos">
              <dl className="grid grid-cols-2 gap-4">
                <SummaryItem label="Total">
                  {formatAmount(order.totalAmount, order.currencyCode)}
                </SummaryItem>
                <SummaryItem label="Pagado">
                  {formatAmount(order.paidAmount, order.currencyCode)}
                </SummaryItem>
                <SummaryItem label="Saldo">
                  <span className="text-base font-semibold">
                    {formatAmount(order.balance, order.currencyCode)}
                  </span>
                </SummaryItem>
                {canReceivePayments(order.status) ||
                Number(order.paidAmount) > 0 ? (
                  <SummaryItem label="Estado de pago">
                    <PaymentStatusBadge status={order.paymentStatus} />
                  </SummaryItem>
                ) : null}
              </dl>
            </FormSection>

            <FormSection title="Datos de la orden">
              <dl className="grid grid-cols-2 gap-4">
                <SummaryItem label="Proveedor" className="col-span-2">
                  {!order.supplierName ? (
                    "—"
                  ) : canViewSupplier ? (
                    <Link
                      href={`/suppliers/${order.supplierId}`}
                      className="underline underline-offset-2"
                    >
                      {order.supplierName}
                    </Link>
                  ) : (
                    order.supplierName
                  )}
                </SummaryItem>
                <SummaryItem label="Moneda">
                  {order.currencyCode ?? "—"}
                </SummaryItem>
                <SummaryItem label="Vence">
                  <DueDate order={order} />
                </SummaryItem>
                <SummaryItem label="Código de confirmación">
                  {order.confirmationCode ? (
                    <span className="font-mono">{order.confirmationCode}</span>
                  ) : (
                    <span className="text-muted-foreground">Sin confirmar</span>
                  )}
                </SummaryItem>
                <SummaryItem label="Enviada">
                  {order.sentAt ? (
                    formatInLocal(order.sentAt, "dd/MM/yyyy HH:mm")
                  ) : (
                    <span className="text-muted-foreground">No</span>
                  )}
                </SummaryItem>
                <div className="col-span-2 space-y-1">
                  <dt className="text-xs text-muted-foreground">
                    Notas para el proveedor
                  </dt>
                  <dd className="text-sm whitespace-pre-line">
                    {order.notes ?? (
                      <span className="text-muted-foreground">Sin notas</span>
                    )}
                  </dd>
                </div>
              </dl>
            </FormSection>
          </FormRow>

          <FormBand
            title="Líneas"
            description="Lo que se le compra al proveedor, por día del itinerario."
          >
            <PurchaseOrderLinesTable order={order} />
          </FormBand>

          <FormBand
            title="Pagos"
            description="Pagos al proveedor en la moneda de la orden."
          >
            <SupplierPaymentsSection order={order} />
          </FormBand>
        </FormLayout>
      </div>
    </PageContainer>
  );
}

function SummaryItem({
  label,
  children,
  className,
}: {
  label: string;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn("min-w-0 space-y-1", className)}>
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="text-sm font-medium tabular-nums">{children}</dd>
    </div>
  );
}

function DueDate({ order }: { order: PurchaseOrderResponse }) {
  // Un borrador todavía no es deuda y una anulada no debe nada.
  const overdue =
    canReceivePayments(order.status) &&
    isOverdue(order.paymentDueDate, order.balance);
  return (
    <span className={cn(overdue && "text-destructive")}>
      {formatDueDate(order.paymentDueDate)}
      {overdue ? " · vencida" : ""}
    </span>
  );
}

/** Lo que pide hablar con el proveedor va arriba de todo, no escondido en un badge. */
function PurchaseOrderAlerts({ order }: { order: PurchaseOrderResponse }) {
  const alerts: { key: string; tone: "warning" | "danger"; text: string }[] =
    [];
  if (order.bookingCancelled) {
    alerts.push({
      key: "booking-cancelled",
      tone: "warning",
      text: "La reserva se canceló y esta orden sigue viva: anúlala con el proveedor.",
    });
  }
  if (order.requiresSupplierRefund) {
    alerts.push({
      key: "refund",
      tone: "danger",
      text: `Orden anulada con ${formatAmount(order.paidAmount, order.currencyCode)} pagados: el proveedor tiene que devolverlos.`,
    });
  }
  if (order.status === "CANCELLED") {
    alerts.push({
      key: "cancelled",
      tone: "warning",
      text: `Anulada${
        order.cancelledAt
          ? ` el ${formatInLocal(order.cancelledAt, "dd/MM/yyyy")}`
          : ""
      }${order.cancellationReason ? `: ${order.cancellationReason}` : "."}`,
    });
  }
  if (alerts.length === 0) return null;

  return (
    <div className="space-y-2">
      {alerts.map((alert) => (
        <div
          key={alert.key}
          role="status"
          className={cn(
            "flex items-start gap-2 rounded-xl border px-4 py-3 text-sm",
            alert.tone === "danger"
              ? "border-destructive/40 bg-destructive/5 text-destructive"
              : "border-amber-500/40 bg-amber-500/10 text-amber-800 dark:text-amber-300",
          )}
        >
          <AlertTriangleIcon className="mt-0.5 size-4 shrink-0" />
          <span>{alert.text}</span>
        </div>
      ))}
    </div>
  );
}
