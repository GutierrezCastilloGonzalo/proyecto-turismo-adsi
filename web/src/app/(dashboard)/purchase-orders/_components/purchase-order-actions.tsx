"use client";

import { BadgeCheckIcon, BanIcon, PencilIcon, SendIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { useAuthorization } from "@/hooks/use-authorization";
import { purchaseOrderPermissions } from "@/lib/purchase-permissions";

import { formatAmount } from "../_constants/purchase-order-display";
import type { PurchaseOrderResponse } from "../_hooks/use-purchase-order";
import { usePurchaseOrderActions } from "../_hooks/use-purchase-order-actions";
import {
  CANCELLATION_REASON_MAX_LENGTH,
  CONFIRMATION_CODE_MAX_LENGTH,
  toUpdatePurchaseOrderBody,
} from "../_schemas/purchase-order-schema";
import { PurchaseOrderDetailsDialog } from "./purchase-order-details-dialog";
import { TextPromptDialog } from "./text-prompt-dialog";

type Props = { order: PurchaseOrderResponse };

type OpenDialog = "details" | "send" | "confirm" | "cancel" | null;

/**
 * Acciones de la cabecera según estado y permiso: Enviar (borrador), Confirmar
 * con el código del proveedor (enviada), Anular con motivo (cualquiera viva) y
 * editar notas/vencimiento (cualquiera viva). Una anulada no tiene acciones.
 */
export function PurchaseOrderActions({ order }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canUpdate = canAccessPermission(
    purchaseOrderPermissions.update.resource,
    purchaseOrderPermissions.update.action,
  );
  const canChangeStatus = canAccessPermission(
    purchaseOrderPermissions.changeStatus.resource,
    purchaseOrderPermissions.changeStatus.action,
  );
  const canCancel = canAccessPermission(
    purchaseOrderPermissions.cancel.resource,
    purchaseOrderPermissions.cancel.action,
  );

  const actions = usePurchaseOrderActions(order.id);
  const [dialog, setDialog] = useState<OpenDialog>(null);

  const isLive = order.status !== "CANCELLED";
  const showSend = canChangeStatus && order.status === "DRAFT";
  const showConfirm = canChangeStatus && order.status === "SENT";
  const showCancel = canCancel && isLive;
  const showDetails = canUpdate && isLive;
  const paid = Number(order.paidAmount);

  if (!showSend && !showConfirm && !showCancel && !showDetails) return null;

  const closeOn = (open: boolean) => {
    if (!open) setDialog(null);
  };

  return (
    <div className="flex flex-wrap items-center gap-2">
      {showDetails ? (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => setDialog("details")}
        >
          <PencilIcon className="size-4" />
          Editar datos
        </Button>
      ) : null}
      {showCancel ? (
        <Button
          type="button"
          variant="destructive"
          size="sm"
          onClick={() => setDialog("cancel")}
        >
          <BanIcon className="size-4" />
          Anular
        </Button>
      ) : null}
      {showSend ? (
        <Button
          type="button"
          size="sm"
          disabled={order.lines.length === 0}
          title={
            order.lines.length === 0
              ? "La orden no tiene líneas: no se puede enviar"
              : undefined
          }
          onClick={() => setDialog("send")}
        >
          <SendIcon className="size-4" />
          Enviar al proveedor
        </Button>
      ) : null}
      {showConfirm ? (
        <Button type="button" size="sm" onClick={() => setDialog("confirm")}>
          <BadgeCheckIcon className="size-4" />
          Confirmar
        </Button>
      ) : null}

      <PurchaseOrderDetailsDialog
        open={dialog === "details"}
        onOpenChange={closeOn}
        order={order}
        isPending={actions.isUpdating}
        onSubmit={(values) =>
          actions.updateAsync(toUpdatePurchaseOrderBody(values))
        }
      />

      <ConfirmDialog
        open={dialog === "send"}
        onOpenChange={closeOn}
        title={`Enviar ${order.code} al proveedor`}
        description="Las líneas quedan fijas: después de enviar ya no se editan ni se quitan. Desde ese momento se pueden registrar pagos."
        confirmLabel="Enviar"
        isPending={actions.isSending}
        onConfirm={() => {
          actions
            .sendAsync()
            .then(() => setDialog(null))
            .catch(() => {
              // El hook ya avisó con un toast.
            });
        }}
      />

      <TextPromptDialog
        open={dialog === "confirm"}
        onOpenChange={closeOn}
        title={`Confirmar ${order.code}`}
        description="Anota el código con el que el proveedor confirmó la reserva del servicio."
        label="Código de confirmación del proveedor"
        placeholder="Ej. LOC-12345"
        maxLength={CONFIRMATION_CODE_MAX_LENGTH}
        confirmLabel="Confirmar"
        isPending={actions.isConfirming}
        onConfirm={(code) => actions.confirmAsync(code)}
      />

      <TextPromptDialog
        open={dialog === "cancel"}
        onOpenChange={closeOn}
        title={`Anular ${order.code}`}
        description={
          paid > 0
            ? `Es definitivo y libera sus costos para volver a comprarlos. Lo pagado (${formatAmount(order.paidAmount, order.currencyCode)}) queda como devolución pendiente del proveedor.`
            : "Es definitivo y libera sus costos para volver a comprarlos."
        }
        label="Motivo"
        placeholder="Por qué se anula"
        maxLength={CANCELLATION_REASON_MAX_LENGTH}
        multiline
        destructive
        confirmLabel="Anular orden"
        isPending={actions.isCancelling}
        onConfirm={(reason) => actions.cancelAsync(reason)}
      />
    </div>
  );
}
