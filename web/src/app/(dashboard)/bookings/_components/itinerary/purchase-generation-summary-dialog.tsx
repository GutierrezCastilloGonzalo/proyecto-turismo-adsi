"use client";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";

import type {
  GeneratePurchaseOrdersResponse,
  PurchaseOrderResponse,
} from "../../_hooks/use-itinerary-purchases";

/** Motivos con los que la API omite un costo al generar compras. */
export const SKIP_REASON_LABELS: Record<string, string> = {
  NO_SUPPLIER: "sin proveedor",
  FREE: "gratis",
  ALREADY_ORDERED: "ya comprado",
};

function skipReasonLabel(reason: string) {
  return SKIP_REASON_LABELS[reason] ?? reason;
}

function skipReasonCountLabel(count: number, reason: string) {
  if (reason === "ALREADY_ORDERED") {
    return `${count} ${count === 1 ? "ya comprado" : "ya comprados"}`;
  }
  return `${count} ${skipReasonLabel(reason)}`;
}

function plural(count: number, singular: string, pluralForm: string) {
  return `${count} ${count === 1 ? singular : pluralForm}`;
}

/**
 * Aviso de una sola línea para "Generar compra" de un costo: con un costo no
 * hace falta un resumen, alcanza con decir dónde quedó o por qué no se pidió.
 */
export function describeSingleGeneration(
  result: GeneratePurchaseOrdersResponse,
): { tone: "success" | "warning"; message: string } {
  const created = result.created[0];
  if (created) {
    return {
      tone: "success",
      message: `Orden ${created.code} creada${
        created.supplierName ? ` para ${created.supplierName}` : ""
      }`,
    };
  }
  const updated = result.updated[0];
  if (updated) {
    return {
      tone: "success",
      message: `Agregado al borrador ${updated.code}`,
    };
  }
  const skipped = result.skipped[0];
  return {
    tone: "warning",
    message: skipped
      ? `No se generó la compra: ${skipReasonLabel(skipped.reason)}`
      : "No había nada que comprar",
  };
}

type Props = {
  result: GeneratePurchaseOrdersResponse | null;
  /** Costo → "Día 2 · Servicio · Proveedor", para nombrar los omitidos. */
  costLabels: ReadonlyMap<string, string>;
  onClose: () => void;
};

/** Resumen de "Generar compras": qué órdenes nacieron, cuáles crecieron y qué quedó fuera. */
export function PurchaseGenerationSummaryDialog({
  result,
  costLabels,
  onClose,
}: Props) {
  const created = result?.created ?? [];
  const updated = result?.updated ?? [];
  const skipped = result?.skipped ?? [];
  const withoutSupplier = skipped.filter(
    (item) => item.reason === "NO_SUPPLIER",
  );
  const skippedByReason = new Map<string, number>();
  for (const item of skipped) {
    if (item.reason === "NO_SUPPLIER") continue;
    skippedByReason.set(
      item.reason,
      (skippedByReason.get(item.reason) ?? 0) + 1,
    );
  }
  const nothingDone = created.length === 0 && updated.length === 0;

  return (
    <Dialog
      open={result !== null}
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>
            {nothingDone ? "No se generaron compras" : "Compras generadas"}
          </DialogTitle>
          <DialogDescription>
            {[
              plural(created.length, "orden nueva", "órdenes nuevas"),
              plural(
                updated.length,
                "borrador ampliado",
                "borradores ampliados",
              ),
              plural(
                withoutSupplier.length,
                "costo sin proveedor",
                "costos sin proveedor",
              ),
            ].join(" · ")}
            . Los demás omitidos se agrupan por motivo.
          </DialogDescription>
        </DialogHeader>

        <OrderSection title="Órdenes nuevas" orders={created} />
        <OrderSection title="Borradores ampliados" orders={updated} />

        {withoutSupplier.length > 0 ? (
          <section className="space-y-1">
            <h4 className="text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
              Sin proveedor
            </h4>
            <ul className="divide-y divide-border/60">
              {withoutSupplier.map((item) => (
                <li key={item.costId} className="py-1.5">
                  <span className="min-w-0 truncate">
                    {costLabels.get(item.costId) ?? "Costo"}
                  </span>
                </li>
              ))}
            </ul>
          </section>
        ) : null}

        {skippedByReason.size > 0 ? (
          <section className="space-y-1">
            <h4 className="text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
              Omitidos por motivo
            </h4>
            <p className="overflow-x-auto text-xs text-muted-foreground whitespace-nowrap">
              {[...skippedByReason]
                .map(([reason, count]) => skipReasonCountLabel(count, reason))
                .join(" · ")}
            </p>
          </section>
        ) : null}

        <DialogFooter>
          <Button type="button" onClick={onClose}>
            Entendido
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function OrderSection({
  title,
  orders,
}: {
  title: string;
  orders: PurchaseOrderResponse[];
}) {
  if (orders.length === 0) return null;
  return (
    <section className="space-y-1">
      <h4 className="text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
        {title}
      </h4>
      <ul className="divide-y divide-border/60">
        {orders.map((order) => (
          <li
            key={order.id}
            className="flex items-center justify-between gap-2 py-1.5"
          >
            <span className="min-w-0 truncate">
              <span className="font-mono">{order.code}</span>
              <span className="text-muted-foreground">
                {order.supplierName ? ` · ${order.supplierName}` : ""}
              </span>
            </span>
            <span className="shrink-0 font-mono text-xs tabular-nums">
              {plural(order.lines.length, "línea", "líneas")} ·{" "}
              {Number(order.totalAmount).toFixed(2)} {order.currencyCode ?? ""}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}
