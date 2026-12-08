"use client";

import { HandCoinsIcon } from "lucide-react";
import Link from "next/link";
import { useEffect, useState } from "react";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { PageContainer } from "@/components/layout/page-container";
import { Button } from "@/components/ui/button";
import { DatePickerField } from "@/components/ui/date-picker-field";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { PAYABLES_TABS_HELP } from "@/lib/help/content/purchases";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import {
  purchaseOrderPermissions,
  supplierPaymentPermissions,
} from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import { QueryError } from "../../billing/_components/query-error";
import { PurchaseOrderStatusBadge } from "../../purchase-orders/_components/purchase-order-badges";
import {
  formatAmount,
  formatDueDate,
  isOverdue,
} from "../../purchase-orders/_constants/purchase-order-display";
import { supplierPermissions } from "../../suppliers/_constants/supplier-permissions";
import { useSuppliersSearch } from "../../suppliers/_hooks/use-suppliers-search";
import { usePayables } from "../_hooks/use-payables";
import { PurchaseOrdersTab } from "./purchase-orders-tab";

const TITLE = "Cuentas por pagar";
const DESCRIPTION =
  "Qué se le debe a cada proveedor: órdenes enviadas o confirmadas con saldo, de la que vence primero a la última.";
const PAGE_SIZE = 20;

export function PayablesView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canViewPayables = canAccessPermission(
    supplierPaymentPermissions.view.resource,
    supplierPaymentPermissions.view.action,
  );
  const canViewOrders = canAccessPermission(
    purchaseOrderPermissions.view.resource,
    purchaseOrderPermissions.view.action,
  );
  const canViewSuppliers = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );

  const [tab, setTab] = useState<string | null>(null);
  const activeTab = tab ?? (canViewPayables ? "payables" : "orders");

  useHelpTabs({
    id: "payables",
    title: "Bandejas de Cuentas por Pagar",
    tabs: [
      ...(canViewPayables
        ? [{ value: "payables" as const, label: "Cuentas por pagar" }]
        : []),
      ...(canViewOrders
        ? [{ value: "orders" as const, label: "Órdenes de compra" }]
        : []),
    ],
    active: activeTab,
    help: PAYABLES_TABS_HELP,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle={TITLE}>
        {null}
      </PageContainer>
    );
  }

  if (!canViewPayables && !canViewOrders) {
    return (
      <PageContainer pageTitle={TITLE}>
        <div className="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed px-6 py-16 text-center">
          <div className="flex size-12 items-center justify-center rounded-full bg-muted">
            <HandCoinsIcon className="size-6 text-muted-foreground" />
          </div>
          <div className="space-y-1">
            <h2 className="text-lg font-medium">Sin acceso</h2>
            <p className="max-w-sm text-sm text-muted-foreground">
              Necesitas el permiso SupplierPayment:ViewResource o
              PurchaseOrder:ViewResource para ver las cuentas por pagar.
            </p>
          </div>
          <Button
            variant="outline"
            nativeButton={false}
            render={<Link href="/" />}
          >
            Volver al inicio
          </Button>
        </div>
      </PageContainer>
    );
  }

  return (
    <PageContainer pageTitle={TITLE} pageDescription={DESCRIPTION}>
      <Tabs
        value={activeTab}
        onValueChange={(value) => {
          if (typeof value === "string") setTab(value);
        }}
        className="w-full gap-0"
      >
        <TabsList
          variant="line"
          className="h-auto w-full justify-start gap-0 overflow-x-auto"
        >
          {canViewPayables ? (
            <TabsTrigger value="payables" className="shrink-0 px-3">
              Cuentas por pagar
            </TabsTrigger>
          ) : null}
          {canViewOrders ? (
            <TabsTrigger value="orders" className="shrink-0 px-3">
              Órdenes de compra
            </TabsTrigger>
          ) : null}
        </TabsList>

        {canViewPayables ? (
          <TabsContent value="payables" className="pt-6">
            <PayablesContent canViewSuppliers={canViewSuppliers} />
          </TabsContent>
        ) : null}
        {canViewOrders ? (
          <TabsContent value="orders" className="pt-6">
            <PurchaseOrdersTab canViewSuppliers={canViewSuppliers} />
          </TabsContent>
        ) : null}
      </Tabs>
    </PageContainer>
  );
}

function PayablesContent({ canViewSuppliers }: { canViewSuppliers: boolean }) {
  const [supplierId, setSupplierId] = useState<string | null>(null);
  const [currencyId, setCurrencyId] = useState<string | null>(null);
  const [dueBefore, setDueBefore] = useState("");
  const [page, setPage] = useState(1);

  const suppliers = useSuppliersSearch({
    enabled: canViewSuppliers,
    includeInactive: true,
  });
  const payables = usePayables({
    supplierId,
    currencyId,
    dueBefore,
    page,
    pageSize: PAGE_SIZE,
  });

  const items = payables.data?.items ?? [];
  const totals = payables.data?.totals ?? [];
  const total = Number(payables.data?.total ?? 0);
  const lastPage = Math.max(1, Number(payables.data?.totalPages ?? 1));
  const hasFilters = Boolean(supplierId || currencyId || dueBefore);

  // Si al registrar o anular pagos en otra pestaña la lista se achica, la
  // página actual puede quedar fuera de rango: se baja a la última.
  useEffect(() => {
    if (payables.data && !payables.isPlaceholderData && page > lastPage) {
      setPage(lastPage);
    }
  }, [payables.data, payables.isPlaceholderData, page, lastPage]);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        {canViewSuppliers ? (
          <div className="w-64 space-y-1">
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
            />
          </div>
        ) : null}
        <div className="w-56 space-y-1">
          <span className="text-xs text-muted-foreground">Moneda</span>
          <CurrencySearchField
            noLabel
            value={currencyId}
            onValueChange={(id) => {
              setCurrencyId(id ?? null);
              setPage(1);
            }}
            placeholder="Todas las monedas"
          />
        </div>
        <div className="w-48 space-y-1">
          <span className="text-xs text-muted-foreground">Vence hasta</span>
          <DatePickerField
            value={dueBefore}
            onChange={(value) => {
              setDueBefore(value);
              setPage(1);
            }}
            placeholder="Cualquier fecha"
          />
        </div>
        {hasFilters ? (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={() => {
              setSupplierId(null);
              setCurrencyId(null);
              setDueBefore("");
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

      {totals.length > 0 ? (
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
      ) : null}

      {payables.isLoading && !payables.data ? (
        <Skeleton className="h-64 rounded-xl" />
      ) : payables.isError ? (
        <QueryError
          error={payables.error}
          onRetry={() => void payables.refetch()}
        />
      ) : items.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
          {hasFilters
            ? "No hay órdenes con saldo para este filtro."
            : "No hay nada pendiente de pago a proveedores."}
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
                  <TableRow key={item.purchaseOrderId}>
                    <TableCell className="text-sm">
                      <Link
                        href={`/purchase-orders/${item.purchaseOrderId}`}
                        className="font-mono underline underline-offset-2"
                      >
                        {item.code}
                      </Link>
                    </TableCell>
                    <TableCell className="text-sm">
                      <Link
                        href={`/bookings/${item.bookingId}?tab=purchases`}
                        className="font-mono text-muted-foreground underline underline-offset-2"
                      >
                        {item.bookingCode}
                      </Link>
                    </TableCell>
                    <TableCell className="text-sm">
                      {item.supplierName}
                    </TableCell>
                    <TableCell>
                      <PurchaseOrderStatusBadge status={item.status} />
                    </TableCell>
                    <TableCell
                      className={cn(
                        "text-sm",
                        overdue ? "text-destructive" : "text-muted-foreground",
                      )}
                    >
                      {formatDueDate(item.paymentDueDate)}
                      {overdue ? " · vencida" : ""}
                    </TableCell>
                    <TableCell className="text-right text-sm tabular-nums">
                      {formatAmount(item.totalAmount, item.currencyCode)}
                    </TableCell>
                    <TableCell className="text-right text-sm text-muted-foreground tabular-nums">
                      {formatAmount(item.paidAmount)}
                    </TableCell>
                    <TableCell className="text-right text-sm font-semibold tabular-nums">
                      {formatAmount(item.balance, item.currencyCode)}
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
