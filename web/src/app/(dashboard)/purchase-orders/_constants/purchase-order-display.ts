import type { components } from "@/lib/api-types";
import { formatDateISOStringShort, todayLocalISO } from "@/lib/date";

type BadgeTone = "secondary" | "info" | "success" | "warning" | "outline";

/** Estado de la orden. Mismos colores que el badge del itinerario. */
export const PURCHASE_ORDER_STATUS_META: Record<
  string,
  { label: string; variant: BadgeTone }
> = {
  DRAFT: { label: "Borrador", variant: "secondary" },
  SENT: { label: "Enviada", variant: "info" },
  CONFIRMED: { label: "Confirmada", variant: "success" },
  CANCELLED: { label: "Anulada", variant: "outline" },
};

/** Cuánto del total se le entregó al proveedor (`paymentStatus` de la API). */
export const PAYMENT_STATUS_META: Record<
  string,
  { label: string; variant: BadgeTone }
> = {
  UNPAID: { label: "Sin pagar", variant: "warning" },
  PARTIAL: { label: "Pago parcial", variant: "info" },
  PAID: { label: "Pagada", variant: "success" },
};

type SupplierPaymentMethod = components["schemas"]["SupplierPaymentMethod"];

export const SUPPLIER_PAYMENT_METHOD_VALUES = [
  "Transfer",
  "Cash",
  "Card",
] as const satisfies readonly SupplierPaymentMethod[];

/** `items` del Select y etiquetas de la lista salen de acá (skill `new-form`). */
export const SUPPLIER_PAYMENT_METHODS = [
  { value: "Transfer", label: "Transferencia" },
  { value: "Cash", label: "Efectivo" },
  { value: "Card", label: "Tarjeta" },
] as const satisfies readonly {
  value: SupplierPaymentMethod;
  label: string;
}[];

export function supplierPaymentMethodLabel(method: string): string {
  return (
    SUPPLIER_PAYMENT_METHODS.find((option) => option.value === method)?.label ??
    method
  );
}

/** Sólo una orden enviada o confirmada recibe pagos (regla de la API). */
export function canReceivePayments(status: string): boolean {
  return status === "SENT" || status === "CONFIRMED";
}

/** `1234.5` + `"PEN"` → `"1234.50 PEN"`, como el resto del admin. */
export function formatAmount(
  value: number | string,
  currency?: string | null,
): string {
  const amount = Number(value);
  const text = Number.isFinite(amount) ? amount.toFixed(2) : "—";
  return currency ? `${text} ${currency}` : text;
}

/** Vencimiento `yyyy-MM-dd` → "15 ene 2026"; sin fecha, "Sin vencimiento". */
export function formatDueDate(ymd: string | null | undefined): string {
  return ymd ? formatDateISOStringShort(ymd) : "Sin vencimiento";
}

/** Vencida = el vencimiento ya pasó (en Lima) y todavía se debe algo. */
export function isOverdue(
  ymd: string | null | undefined,
  balance: number | string,
): boolean {
  return Boolean(ymd) && Number(balance) > 0 && String(ymd) < todayLocalISO();
}
