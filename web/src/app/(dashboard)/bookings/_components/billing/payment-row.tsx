"use client";

import {
  ArchiveIcon,
  CheckIcon,
  PaperclipIcon,
  PencilIcon,
  RotateCcwIcon,
  UndoIcon,
  XIcon,
} from "lucide-react";
import { useId, useRef } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import type { components } from "@/lib/api-types";
import { cn } from "@/lib/utils";

import {
  METHODS_REQUIRING_RECEIPT,
  PAYMENT_METHODS,
  PAYMENT_STATUS_LABELS,
} from "../../_schemas/payment-schema";

type Payment = components["schemas"]["PaymentResponse"];

type Props = {
  payment: Payment;
  bookingCurrency: string;
  canUpdate: boolean;
  canReview: boolean;
  canRefund: boolean;
  canArchive: boolean;
  isBusy: boolean;
  onEdit: () => void;
  onApprove: () => void;
  onReject: () => void;
  onRefund: () => void;
  onArchive: () => void;
  onRestore: () => void;
  onUploadReceipt: (file: File) => void;
};

function methodLabel(method: string) {
  return PAYMENT_METHODS.find((x) => x.value === method)?.label ?? method;
}

/** Tasa con 4 decimales fijos (solo display); `—` si no es un número finito. */
function formatRate4(rate: number | string) {
  const value = Number(rate);
  return Number.isFinite(value) ? value.toFixed(4) : "—";
}

export function PaymentRow({
  payment,
  bookingCurrency,
  canUpdate,
  canReview,
  canRefund,
  canArchive,
  isBusy,
  onEdit,
  onApprove,
  onReject,
  onRefund,
  onArchive,
  onRestore,
  onUploadReceipt,
}: Props) {
  const fileInputId = useId();
  const fileInput = useRef<HTMLInputElement>(null);

  const isPending = payment.status === "Verifying";
  const isApproved = payment.status === "Approved";
  const isRefund = Boolean(payment.reversesPaymentId);

  // El backend bloquea aprobar sin comprobante en tarjeta y transferencia; se avisa acá antes de
  // que el asesor se choque con el error.
  const needsReceipt =
    METHODS_REQUIRING_RECEIPT.includes(payment.method) && !payment.receiptUrl;

  const sameCurrency =
    payment.currency.toUpperCase() === bookingCurrency.toUpperCase();

  return (
    <li
      className={cn(
        "flex flex-wrap items-start justify-between gap-3 rounded-xl border px-3 py-2.5",
        isRefund ? "border-amber-500/40 bg-amber-500/5" : "border-border/60",
        !payment.isActive && "opacity-60",
      )}
    >
      <div className="min-w-0 space-y-1">
        <p className="text-sm font-medium">
          {isRefund ? "− " : "+ "}
          {Number(payment.convertedAmount).toFixed(2)} {bookingCurrency}
          {!sameCurrency ? (
            <span className="ml-2 font-normal text-muted-foreground">
              ({Number(payment.amount).toFixed(2)} {payment.currency} ÷{" "}
              {formatRate4(payment.exchangeRate)})
            </span>
          ) : null}
        </p>
        <p className="text-xs text-muted-foreground">
          {isRefund ? "Devolución · " : ""}
          {methodLabel(payment.method)} ·{" "}
          {new Intl.DateTimeFormat("es-PE", {
            timeZone: "America/Lima",
          }).format(new Date(payment.paymentDate))}
          {payment.reference ? ` · ${payment.reference}` : ""}
          {payment.isActive ? "" : " · archivado"}
        </p>
        <div className="flex flex-wrap items-center gap-2">
          <Badge
            variant={
              isApproved ? "default" : isPending ? "secondary" : "outline"
            }
          >
            {PAYMENT_STATUS_LABELS[payment.status] ?? payment.status}
          </Badge>
          {payment.receiptUrl ? (
            <a
              href={payment.receiptUrl}
              target="_blank"
              rel="noreferrer"
              className="text-xs underline underline-offset-2"
            >
              Ver comprobante
            </a>
          ) : null}
          {needsReceipt && isPending ? (
            <span className="text-xs text-amber-600 dark:text-amber-400">
              Falta comprobante para aprobar
            </span>
          ) : null}
        </div>
      </div>

      <div className="flex flex-wrap gap-1">
        {/* Editar sólo en verificación: un aprobado se corrige con una devolución, no cambiándole
            el monto por debajo. */}
        {canUpdate && isPending && payment.isActive ? (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            disabled={isBusy}
            onClick={onEdit}
          >
            <PencilIcon className="size-3.5" />
            Editar
          </Button>
        ) : null}

        {canUpdate && payment.isActive ? (
          <>
            <input
              id={fileInputId}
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
              {payment.receiptUrl ? "Reemplazar" : "Comprobante"}
            </Button>
          </>
        ) : null}

        {canReview && isPending && payment.isActive ? (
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

        {/* Devolver sólo un abono aprobado, y nunca una devolución. */}
        {canRefund && isApproved && !isRefund && payment.isActive ? (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            disabled={isBusy}
            onClick={onRefund}
          >
            <UndoIcon className="size-3.5" />
            Devolver
          </Button>
        ) : null}

        {canArchive && payment.isActive && !isApproved ? (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            disabled={isBusy}
            onClick={onArchive}
          >
            <ArchiveIcon className="size-3.5" />
            Archivar
          </Button>
        ) : null}

        {canArchive && !payment.isActive ? (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            disabled={isBusy}
            onClick={onRestore}
          >
            <RotateCcwIcon className="size-3.5" />
            Reactivar
          </Button>
        ) : null}
      </div>
    </li>
  );
}
