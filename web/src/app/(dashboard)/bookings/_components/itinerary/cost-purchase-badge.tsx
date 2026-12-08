import Link from "next/link";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import type {
  CostPurchaseState,
  LivePurchaseOrderStatus,
} from "../../_hooks/use-itinerary-purchases";

const STATUS_META: Record<
  LivePurchaseOrderStatus,
  { label: string; variant: "secondary" | "info" | "success"; title: string }
> = {
  DRAFT: {
    label: "Borrador",
    variant: "secondary",
    title:
      "En una orden de compra en borrador: todavía no se envió al proveedor",
  },
  SENT: {
    label: "Enviada",
    variant: "info",
    title: "Orden enviada al proveedor: falta que la confirme",
  },
  CONFIRMED: {
    label: "Confirmada",
    variant: "success",
    title: "El proveedor confirmó la orden",
  },
};

type Props = {
  state: CostPurchaseState | undefined;
  hasSupplier: boolean;
  isFree: boolean;
  className?: string;
};

/**
 * Si el costo ya se le pidió al proveedor. Un costo gratis no se compra, así
 * que no lleva badge salvo que haya quedado en una orden de antes. "Sin
 * proveedor" va en ámbar porque es el único que pide una acción.
 */
export function CostPurchaseBadge({
  state,
  hasSupplier,
  isFree,
  className,
}: Props) {
  if (state) {
    const meta = STATUS_META[state.status];
    // El badge entero lleva al detalle de la orden: mismo aspecto, navegable.
    return (
      <Badge
        variant={meta.variant}
        className={cn("font-normal", className)}
        title={meta.title}
        render={<Link href={`/purchase-orders/${state.orderId}`} />}
      >
        {meta.label} ·{" "}
        <span className="font-mono underline-offset-2 group-hover/badge:underline">
          {state.orderCode}
        </span>
        <span className="sr-only"> (ver la orden de compra)</span>
      </Badge>
    );
  }
  if (isFree) return null;
  if (!hasSupplier) {
    // En ámbar: es el único estado que pide una acción antes de poder comprar.
    return (
      <Badge
        variant="warning"
        className={cn("font-normal", className)}
        title="Sin proveedor asignado: asígnale uno para poder generar su compra"
      >
        Sin proveedor
      </Badge>
    );
  }
  return (
    <Badge
      variant="outline"
      className={cn("font-normal text-muted-foreground", className)}
      title="Todavía no hay orden de compra para este costo"
    >
      Sin compra
    </Badge>
  );
}
