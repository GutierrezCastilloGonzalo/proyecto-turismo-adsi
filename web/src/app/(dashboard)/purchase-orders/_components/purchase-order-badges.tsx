import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import {
  PAYMENT_STATUS_META,
  PURCHASE_ORDER_STATUS_META,
} from "../_constants/purchase-order-display";

type Props = { status: string; className?: string };

export function PurchaseOrderStatusBadge({ status, className }: Props) {
  const meta = PURCHASE_ORDER_STATUS_META[status];
  return (
    <Badge
      variant={meta?.variant ?? "outline"}
      className={cn("font-normal", className)}
    >
      {meta?.label ?? status}
    </Badge>
  );
}

export function PaymentStatusBadge({ status, className }: Props) {
  const meta = PAYMENT_STATUS_META[status];
  return (
    <Badge
      variant={meta?.variant ?? "outline"}
      className={cn("font-normal", className)}
    >
      {meta?.label ?? status}
    </Badge>
  );
}

/**
 * Los dos avisos que piden hablar con el proveedor. Van juntos porque la
 * pestaña Compras y el detalle los muestran igual.
 */
export function PurchaseOrderWarningBadges({
  bookingCancelled,
  requiresSupplierRefund,
}: {
  bookingCancelled: boolean;
  requiresSupplierRefund: boolean;
}) {
  if (!bookingCancelled && !requiresSupplierRefund) return null;
  return (
    <span className="inline-flex flex-wrap gap-1">
      {bookingCancelled ? (
        <Badge
          variant="warning"
          className="font-normal"
          title="La reserva se canceló y esta orden sigue viva: anúlala con el proveedor"
        >
          Reserva cancelada
        </Badge>
      ) : null}
      {requiresSupplierRefund ? (
        <Badge
          variant="danger"
          className="font-normal"
          title="Orden anulada con pagos entregados: el proveedor tiene que devolverlos"
        >
          Devolución pendiente
        </Badge>
      ) : null}
    </span>
  );
}
