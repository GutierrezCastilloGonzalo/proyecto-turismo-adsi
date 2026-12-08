"use client";

import { PencilIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import {
  Table,
  TableBody,
  TableCell,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useAuthorization } from "@/hooks/use-authorization";
import { formatDateISOStringShort } from "@/lib/date";
import { purchaseOrderPermissions } from "@/lib/purchase-permissions";

import { BILLING_UNIT_LABELS } from "../../tours/_schemas/itinerary-cost-schema";
import { formatAmount } from "../_constants/purchase-order-display";
import type {
  PurchaseOrderLineResponse,
  PurchaseOrderResponse,
} from "../_hooks/use-purchase-order";
import { usePurchaseOrderLines } from "../_hooks/use-purchase-order-lines";
import { toUpdatePurchaseOrderLineBody } from "../_schemas/purchase-order-line-schema";
import { PurchaseOrderLineDialog } from "./purchase-order-line-dialog";

type Props = { order: PurchaseOrderResponse };

/** Las líneas sólo se tocan en borrador: al enviar quedan fijas (regla de la API). */
export function PurchaseOrderLinesTable({ order }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canEdit =
    order.status === "DRAFT" &&
    canAccessPermission(
      purchaseOrderPermissions.update.resource,
      purchaseOrderPermissions.update.action,
    );

  const { updateLineAsync, removeLineAsync, isUpdating, isRemoving } =
    usePurchaseOrderLines(order.id);
  const [editing, setEditing] = useState<PurchaseOrderLineResponse | null>(
    null,
  );
  const [removing, setRemoving] = useState<PurchaseOrderLineResponse | null>(
    null,
  );

  if (order.lines.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-border/70 px-4 py-8 text-center text-sm text-muted-foreground">
        {order.status === "DRAFT"
          ? "La orden no tiene líneas. Genera compras desde el itinerario de la reserva o anula este borrador."
          : "La orden no tiene líneas."}
      </p>
    );
  }

  return (
    <>
      <div className="overflow-x-auto rounded-xl border border-border/60">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="w-16">Día</TableHead>
              <TableHead>Servicio</TableHead>
              <TableHead>Unidad</TableHead>
              <TableHead className="text-right">Cantidad</TableHead>
              <TableHead className="text-right">Precio unitario</TableHead>
              <TableHead className="text-right">Total</TableHead>
              {canEdit ? (
                <TableHead className="w-24">
                  <span className="sr-only">Acciones</span>
                </TableHead>
              ) : null}
            </TableRow>
          </TableHeader>
          <TableBody>
            {order.lines.map((line) => (
              <TableRow key={line.id}>
                <TableCell className="text-sm tabular-nums">
                  {line.dayNumber}
                </TableCell>
                <TableCell className="text-sm">
                  <span className="block">{line.serviceName}</span>
                  {line.serviceDate ? (
                    <span className="block text-xs text-muted-foreground">
                      {formatDateISOStringShort(line.serviceDate)}
                    </span>
                  ) : null}
                </TableCell>
                <TableCell className="text-sm text-muted-foreground">
                  {BILLING_UNIT_LABELS[line.billingUnit] ?? line.billingUnit}
                </TableCell>
                <TableCell className="text-right text-sm tabular-nums">
                  {Number(line.quantity)}
                </TableCell>
                <TableCell className="text-right text-sm tabular-nums">
                  {formatAmount(line.unitPrice)}
                </TableCell>
                <TableCell className="text-right text-sm font-medium tabular-nums">
                  {formatAmount(line.lineTotal)}
                </TableCell>
                {canEdit ? (
                  <TableCell>
                    <div className="flex justify-end gap-1">
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon-xs"
                        aria-label={`Editar ${line.serviceName}`}
                        disabled={isUpdating || isRemoving}
                        onClick={() => setEditing(line)}
                      >
                        <PencilIcon />
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon-xs"
                        aria-label={`Quitar ${line.serviceName}`}
                        disabled={isUpdating || isRemoving}
                        onClick={() => setRemoving(line)}
                      >
                        <Trash2Icon />
                      </Button>
                    </div>
                  </TableCell>
                ) : null}
              </TableRow>
            ))}
          </TableBody>
          <TableFooter>
            <TableRow>
              <TableCell colSpan={5} className="text-right text-sm">
                Total
              </TableCell>
              <TableCell className="text-right text-sm font-semibold tabular-nums">
                {formatAmount(order.totalAmount, order.currencyCode)}
              </TableCell>
              {canEdit ? <TableCell /> : null}
            </TableRow>
          </TableFooter>
        </Table>
      </div>

      <PurchaseOrderLineDialog
        line={editing}
        currency={order.currencyCode}
        onOpenChange={(open) => {
          if (!open) setEditing(null);
        }}
        isPending={isUpdating}
        onSubmit={(values) => {
          if (!editing) return Promise.resolve();
          return updateLineAsync(
            editing.id,
            toUpdatePurchaseOrderLineBody(values),
          );
        }}
      />

      <ConfirmDialog
        open={removing !== null}
        onOpenChange={(open) => {
          if (!open) setRemoving(null);
        }}
        title="Quitar línea"
        description={
          removing
            ? `"${removing.serviceName}" (día ${removing.dayNumber}) sale de la orden y su costo vuelve a quedar sin compra en el itinerario.`
            : ""
        }
        confirmLabel="Quitar"
        destructive
        isPending={isRemoving}
        onConfirm={() => {
          if (!removing) return;
          removeLineAsync(removing.id)
            .then(() => setRemoving(null))
            .catch(() => {
              // El hook ya avisó con un toast.
            });
        }}
      />
    </>
  );
}
