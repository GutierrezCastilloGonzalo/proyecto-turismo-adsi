import { z } from "zod";

import type { components } from "@/lib/api-types";
import { todayLocalISO } from "@/lib/date";
import {
  buildAcceptAttribute,
  formatConfigCaption,
  getFileConfig,
  validateAgainstConfig,
} from "@/lib/file-configs";

import { SUPPLIER_PAYMENT_METHOD_VALUES } from "../_constants/purchase-order-display";

/** Tope del dominio (`SupplierPayment`). */
export const REFERENCE_MAX_LENGTH = 255;
export const VOID_REASON_MAX_LENGTH = 500;

/**
 * Mismo criterio que la API (`numeric(12,2)`): hasta 10 enteros y 2 decimales.
 * Sobre el texto tipeado, porque en coma flotante `0.29 * 100` no da 29.
 */
const AMOUNT_RE = /^\d{1,10}(\.\d{1,2})?$/;

/** Céntimos enteros: comparar saldos sin errores de coma flotante. */
function toCents(value: number | string): number {
  return Math.round(Number(value) * 100);
}

/** El esquema depende del saldo de la orden: el pago no puede superarlo. */
export function buildSupplierPaymentSchema(balance: number | string) {
  const balanceCents = toCents(balance);
  const balanceText = (balanceCents / 100).toFixed(2);
  return z.object({
    amount: z
      .string()
      .trim()
      .min(1, "El monto es obligatorio")
      .regex(AMOUNT_RE, "Monto con hasta 2 decimales (ej. 150.50)")
      .refine((value) => toCents(value) > 0, "El monto debe ser mayor a cero")
      .refine(
        (value) => toCents(value) <= balanceCents,
        `El pago no puede superar el saldo (${balanceText})`,
      ),
    /** `yyyy-MM-dd`. Se registra lo ya pagado: no puede ser futura (en Lima). */
    paymentDate: z
      .string()
      .min(1, "La fecha es obligatoria")
      .refine((v) => v <= todayLocalISO(), "La fecha no puede ser futura"),
    method: z.enum(SUPPLIER_PAYMENT_METHOD_VALUES, {
      errorMap: () => ({ message: "Elige el método de pago" }),
    }),
    reference: z
      .string()
      .trim()
      .max(REFERENCE_MAX_LENGTH, `Máximo ${REFERENCE_MAX_LENGTH} caracteres`),
  });
}

export type SupplierPaymentFormValues = z.infer<
  ReturnType<typeof buildSupplierPaymentSchema>
>;

export function emptySupplierPayment(): SupplierPaymentFormValues {
  return {
    amount: "",
    paymentDate: todayLocalISO(),
    method: "Transfer",
    reference: "",
  };
}

/**
 * La API guarda un instante (`DateTimeOffset`) y el admin pide sólo el día: se
 * manda el mediodía de Lima (UTC-5 fijo, Perú no tiene horario de verano), así
 * el día no se corre al mostrarlo en Lima.
 */
export function toPaymentInstant(ymd: string): string {
  return `${ymd}T12:00:00-05:00`;
}

export function toRegisterSupplierPaymentBody(
  values: SupplierPaymentFormValues,
): components["schemas"]["RegisterSupplierPaymentRequest"] {
  return {
    amount: Number(values.amount),
    paymentDate: toPaymentInstant(values.paymentDate),
    method: values.method,
    reference: values.reference.trim() || null,
  };
}

/**
 * Voucher: la config que el back declara en `SupplierPayment.Receipt` (imagen o
 * PDF, hasta 5 MB). De acá salen el `accept` y la validación de cortesía.
 */
const RECEIPT_CONFIG = getFileConfig("SupplierPayment.Receipt");

export const RECEIPT_ACCEPT_ATTRIBUTE = buildAcceptAttribute(RECEIPT_CONFIG);

export const RECEIPT_CAPTION = formatConfigCaption(RECEIPT_CONFIG);

/** Validación de cortesía: el servidor es quien manda. `null` = el archivo sirve. */
export function validateReceiptFile(file: File): string | null {
  return validateAgainstConfig(file, RECEIPT_CONFIG);
}
