"use client";

import { BanIcon, PaperclipIcon, PlusIcon } from "lucide-react";
import { useRef, useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { formatInLocal } from "@/lib/date";
import { supplierPaymentPermissions } from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import {
  canReceivePayments,
  formatAmount,
  supplierPaymentMethodLabel,
} from "../_constants/purchase-order-display";
import type {
  PurchaseOrderResponse,
  SupplierPaymentResponse,
} from "../_hooks/use-purchase-order";
import {
  useSupplierPayments,
  useUploadSupplierPaymentReceipt,
} from "../_hooks/use-supplier-payments";
import {
  RECEIPT_ACCEPT_ATTRIBUTE,
  RECEIPT_CAPTION,
  toRegisterSupplierPaymentBody,
  VOID_REASON_MAX_LENGTH,
  validateReceiptFile,
} from "../_schemas/supplier-payment-schema";
import { RegisterSupplierPaymentDialog } from "./register-supplier-payment-dialog";
import { TextPromptDialog } from "./text-prompt-dialog";

type Props = { order: PurchaseOrderResponse };

/**
 * Los pagos vienen en el detalle de la orden: quien ve la orden los ve. Los
 * botones piden `SupplierPayment:*`, que el Asesor no tiene (lo ve en lectura).
 */
export function SupplierPaymentsSection({ order }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    supplierPaymentPermissions.create.resource,
    supplierPaymentPermissions.create.action,
  );
  const canVoid = canAccessPermission(
    supplierPaymentPermissions.void.resource,
    supplierPaymentPermissions.void.action,
  );

  const { registerAsync, voidAsync, isRegistering, isVoiding } =
    useSupplierPayments(order.id);
  const { uploadReceiptAsync, isUploading } = useUploadSupplierPaymentReceipt();

  const [registerOpen, setRegisterOpen] = useState(false);
  const [voiding, setVoiding] = useState<SupplierPaymentResponse | null>(null);

  const hasBalance = Number(order.balance) > 0;
  const canRegister =
    canCreate && canReceivePayments(order.status) && hasBalance;
  const isBusy = isRegistering || isVoiding || isUploading;

  function uploadReceipt(paymentId: string, file: File) {
    const problem = validateReceiptFile(file);
    if (problem) {
      toast.error(problem);
      return;
    }
    uploadReceiptAsync({ paymentId, file }).catch(() => {
      // El hook ya avisó con un toast.
    });
  }

  return (
    <div className="space-y-3">
      {canRegister ? (
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="text-xs text-muted-foreground">
            Voucher: {RECEIPT_CAPTION}
          </p>
          <Button
            type="button"
            size="sm"
            disabled={isBusy}
            onClick={() => setRegisterOpen(true)}
          >
            <PlusIcon className="size-4" />
            Registrar pago
          </Button>
        </div>
      ) : null}

      {order.payments.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-8 text-center text-sm text-muted-foreground">
          {order.status === "DRAFT"
            ? "Los pagos se registran cuando la orden se envía al proveedor."
            : "Todavía no hay pagos registrados."}
        </p>
      ) : (
        <ul className="space-y-2">
          {order.payments.map((payment) => (
            <SupplierPaymentRow
              key={payment.id}
              payment={payment}
              currency={order.currencyCode}
              canAttach={canCreate && payment.isActive}
              canVoid={canVoid && payment.isActive}
              isBusy={isBusy}
              onUploadReceipt={(file) => uploadReceipt(payment.id, file)}
              onVoid={() => setVoiding(payment)}
            />
          ))}
        </ul>
      )}

      <RegisterSupplierPaymentDialog
        open={registerOpen}
        onOpenChange={setRegisterOpen}
        order={order}
        isPending={isRegistering}
        onSubmit={(values) =>
          registerAsync(toRegisterSupplierPaymentBody(values))
        }
      />

      <TextPromptDialog
        open={voiding !== null}
        onOpenChange={(open) => {
          if (!open) setVoiding(null);
        }}
        title="Anular pago"
        description={
          voiding
            ? `El pago de ${formatAmount(voiding.amount, order.currencyCode)} queda a la vista como anulado y deja de descontar saldo.`
            : ""
        }
        label="Motivo"
        placeholder="Por qué se anula"
        maxLength={VOID_REASON_MAX_LENGTH}
        multiline
        destructive
        confirmLabel="Anular pago"
        isPending={isVoiding}
        onConfirm={(reason) =>
          voiding ? voidAsync(voiding.id, reason) : Promise.resolve()
        }
      />
    </div>
  );
}

function SupplierPaymentRow({
  payment,
  currency,
  canAttach,
  canVoid,
  isBusy,
  onUploadReceipt,
  onVoid,
}: {
  payment: SupplierPaymentResponse;
  currency: string | null;
  canAttach: boolean;
  canVoid: boolean;
  isBusy: boolean;
  onUploadReceipt: (file: File) => void;
  onVoid: () => void;
}) {
  const fileInput = useRef<HTMLInputElement>(null);

  return (
    <li
      className={cn(
        "flex flex-wrap items-start justify-between gap-3 rounded-xl border border-border/60 px-3 py-2.5",
        !payment.isActive && "opacity-60",
      )}
    >
      <div className="min-w-0 space-y-1">
        <p
          className={cn(
            "text-sm font-medium tabular-nums",
            !payment.isActive && "line-through",
          )}
        >
          {formatAmount(payment.amount, currency)}
        </p>
        <p className="text-xs text-muted-foreground">
          {supplierPaymentMethodLabel(payment.method)} ·{" "}
          {formatInLocal(payment.paymentDate, "dd/MM/yyyy")}
          {payment.reference ? ` · ${payment.reference}` : ""}
        </p>
        {payment.isActive ? null : (
          <p className="text-xs text-destructive">
            Anulado{payment.voidReason ? `: ${payment.voidReason}` : ""}
          </p>
        )}
        {payment.receiptUrl ? (
          <a
            href={payment.receiptUrl}
            target="_blank"
            rel="noreferrer"
            className="text-xs underline underline-offset-2"
          >
            Ver voucher
          </a>
        ) : (
          <p className="text-xs text-muted-foreground">Sin voucher</p>
        )}
      </div>

      {canAttach || canVoid ? (
        <div className="flex flex-wrap gap-1">
          {canAttach ? (
            <>
              <input
                ref={fileInput}
                type="file"
                accept={RECEIPT_ACCEPT_ATTRIBUTE}
                className="hidden"
                onChange={(event) => {
                  const file = event.target.files?.[0];
                  if (file) onUploadReceipt(file);
                  // Se limpia para que volver a elegir el mismo archivo dispare el change.
                  event.target.value = "";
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
                {payment.receiptUrl ? "Reemplazar voucher" : "Adjuntar voucher"}
              </Button>
            </>
          ) : null}
          {canVoid ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              disabled={isBusy}
              onClick={onVoid}
            >
              <BanIcon className="size-3.5" />
              Anular
            </Button>
          ) : null}
        </div>
      ) : null}
    </li>
  );
}
