"use client";

import { CheckIcon, PaperclipIcon, SearchIcon, XIcon } from "lucide-react";
import Link from "next/link";
import { useRef, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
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
import type { components } from "@/lib/api-types";
import { paymentPermissions } from "@/lib/billing-permissions";

import { useReviewPayment } from "../../bookings/_hooks/use-payments";
import { useUploadPaymentReceipt } from "../../bookings/_hooks/use-upload-payment-receipt";
import {
  METHODS_REQUIRING_RECEIPT,
  PAYMENT_METHODS,
  PAYMENT_STATUS_LABELS,
} from "../../bookings/_schemas/payment-schema";
import { usePaymentsInbox } from "../_hooks/use-billing-views";
import { QueryError } from "./query-error";

type InboxItem = components["schemas"]["PaymentInboxItemResponse"];

const STATUS_OPTIONS = [
  { value: "Verifying", label: "En verificación" },
  { value: "Approved", label: "Aprobados" },
  { value: "Rejected", label: "Rechazados" },
  { value: "all", label: "Todos" },
] as const;

const PAGE_SIZE = 20;

/** Tasa con 4 decimales fijos (solo display); `—` si no es un número finito. */
function formatRate4(rate: number | string) {
  const value = Number(rate);
  return Number.isFinite(value) ? value.toFixed(4) : "—";
}

export function PaymentsInbox() {
  const { canAccessPermission } = useAuthorization();
  const canReview = canAccessPermission(
    paymentPermissions.changeStatus.resource,
    paymentPermissions.changeStatus.action,
  );
  const canUpload = canAccessPermission(
    paymentPermissions.update.resource,
    paymentPermissions.update.action,
  );

  // Arranca en lo pendiente: es la razón por la que esta vista existe.
  const [status, setStatus] = useState<string>("Verifying");
  const [searchDraft, setSearchDraft] = useState("");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);

  const inbox = usePaymentsInbox({
    status: status === "all" ? undefined : status,
    search,
    page,
    pageSize: PAGE_SIZE,
  });
  const { approveAsync, rejectAsync, isPending } = useReviewPayment();
  const { uploadReceiptAsync, isPending: isUploading } =
    useUploadPaymentReceipt();

  const items = (inbox.data?.items ?? []) as InboxItem[];
  const total = Number(inbox.data?.total ?? 0);
  const lastPage = Math.max(1, Math.ceil(total / PAGE_SIZE));

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end gap-3">
        <form
          className="flex items-end gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            setSearch(searchDraft.trim());
            setPage(1);
          }}
        >
          <Input
            placeholder="Código de reserva, titular o referencia"
            className="w-72"
            value={searchDraft}
            onChange={(e) => setSearchDraft(e.target.value)}
          />
          <Button type="submit" variant="outline" size="sm">
            <SearchIcon className="size-4" />
            Buscar
          </Button>
        </form>

        <Select
          items={STATUS_OPTIONS}
          value={status}
          onValueChange={(value) => {
            if (typeof value !== "string") return;
            setStatus(value);
            setPage(1);
          }}
        >
          <SelectTrigger className="w-48">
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

        <span className="ml-auto text-sm text-muted-foreground">
          {total} movimiento{total === 1 ? "" : "s"}
        </span>
      </div>

      {inbox.isLoading ? (
        <Skeleton className="h-64 rounded-xl" />
      ) : inbox.isError ? (
        <QueryError error={inbox.error} onRetry={() => void inbox.refetch()} />
      ) : items.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
          {status === "Verifying"
            ? "No hay nada esperando verificación."
            : "Sin movimientos para este filtro."}
        </p>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-border/60">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Reserva</TableHead>
                <TableHead>Titular</TableHead>
                <TableHead>Fecha</TableHead>
                <TableHead className="text-right">Monto</TableHead>
                <TableHead>Forma</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead className="text-right">Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {items.map((item) => (
                <InboxRow
                  key={item.id}
                  item={item}
                  canReview={canReview}
                  canUpload={canUpload}
                  isBusy={isPending || isUploading}
                  onApprove={() => void approveAsync(item.id)}
                  onReject={() => void rejectAsync(item.id)}
                  onUploadReceipt={(file) =>
                    void uploadReceiptAsync({ paymentId: item.id, file })
                  }
                />
              ))}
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

function InboxRow({
  item,
  canReview,
  canUpload,
  isBusy,
  onApprove,
  onReject,
  onUploadReceipt,
}: {
  item: InboxItem;
  canReview: boolean;
  canUpload: boolean;
  isBusy: boolean;
  onApprove: () => void;
  onReject: () => void;
  onUploadReceipt: (file: File) => void;
}) {
  const fileInput = useRef<HTMLInputElement>(null);
  const isPendingStatus = item.status === "Verifying";
  const isRefund = Boolean(item.reversesPaymentId);
  const sameCurrency =
    item.currency.toUpperCase() === item.bookingCurrency.toUpperCase();

  // El backend bloquea aprobar sin comprobante; se avisa antes de intentarlo.
  const missingReceipt =
    METHODS_REQUIRING_RECEIPT.includes(item.method) && !item.receiptUrl;

  return (
    <TableRow>
      <TableCell>
        <Link
          href={`/bookings/${item.bookingId}`}
          className="text-sm underline underline-offset-2"
        >
          {item.bookingCode}
        </Link>
      </TableCell>
      <TableCell className="text-sm">{item.holderName}</TableCell>
      <TableCell className="text-sm text-muted-foreground">
        {new Intl.DateTimeFormat("es-PE", {
          timeZone: "America/Lima",
        }).format(new Date(item.paymentDate))}
      </TableCell>
      <TableCell className="text-right text-sm">
        <span className={isRefund ? "text-amber-600 dark:text-amber-400" : ""}>
          {isRefund ? "− " : ""}
          {Number(item.convertedAmount).toFixed(2)} {item.bookingCurrency}
        </span>
        {!sameCurrency ? (
          <span className="block text-xs text-muted-foreground">
            {Number(item.amount).toFixed(2)} {item.currency} ÷{" "}
            {formatRate4(item.exchangeRate)}
          </span>
        ) : null}
      </TableCell>
      <TableCell className="text-sm">
        {PAYMENT_METHODS.find((x) => x.value === item.method)?.label ??
          item.method}
        {item.reference ? (
          <span className="block text-xs text-muted-foreground">
            {item.reference}
          </span>
        ) : null}
      </TableCell>
      <TableCell>
        <Badge variant={item.status === "Approved" ? "default" : "secondary"}>
          {PAYMENT_STATUS_LABELS[item.status] ?? item.status}
        </Badge>
        {isRefund ? (
          <span className="block text-xs text-muted-foreground">
            Devolución
          </span>
        ) : null}
      </TableCell>
      <TableCell className="text-right">
        <div className="flex items-center justify-end gap-1">
          {item.receiptUrl ? (
            <a
              href={item.receiptUrl}
              target="_blank"
              rel="noreferrer"
              className="text-xs underline underline-offset-2"
            >
              Comprobante
            </a>
          ) : null}
          {missingReceipt && isPendingStatus ? (
            <span className="text-xs text-amber-600 dark:text-amber-400">
              Falta comprobante
            </span>
          ) : null}

          {/* Se sube desde acá y no sólo desde la ficha: la bandeja ya dice exactamente qué
              falta, mandar al revisor a otra pantalla a resolverlo sería un rodeo. */}
          {canUpload && isPendingStatus ? (
            <>
              <input
                ref={fileInput}
                type="file"
                accept="image/jpeg,image/png,image/webp,application/pdf"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) onUploadReceipt(file);
                  // Se limpia para que volver a elegir el mismo archivo dispare el change.
                  e.target.value = "";
                }}
              />
              <Button
                type="button"
                variant="ghost"
                size="xs"
                disabled={isBusy}
                onClick={() => fileInput.current?.click()}
              >
                <PaperclipIcon className="size-3.5" />
                {item.receiptUrl ? "Reemplazar" : "Subir"}
              </Button>
            </>
          ) : null}
          {canReview && isPendingStatus ? (
            <>
              <Button
                type="button"
                variant="ghost"
                size="xs"
                disabled={isBusy}
                onClick={onApprove}
              >
                <CheckIcon className="size-3.5" />
                Aprobar
              </Button>
              <Button
                type="button"
                variant="ghost"
                size="xs"
                disabled={isBusy}
                onClick={onReject}
              >
                <XIcon className="size-3.5" />
                Rechazar
              </Button>
            </>
          ) : null}
        </div>
      </TableCell>
    </TableRow>
  );
}
