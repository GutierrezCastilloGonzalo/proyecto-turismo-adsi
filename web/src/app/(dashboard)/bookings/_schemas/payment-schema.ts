import { z } from "zod";

export const PAYMENT_METHODS = [
  { value: "Cash", label: "Efectivo" },
  { value: "Transfer", label: "Transferencia" },
  { value: "Card", label: "Tarjeta" },
] as const;

/** Tarjeta y transferencia necesitan comprobante para poder aprobarse. */
export const METHODS_REQUIRING_RECEIPT = ["Transfer", "Card"];

export const PAYMENT_STATUS_LABELS: Record<string, string> = {
  Verifying: "En verificación",
  Approved: "Aprobado",
  Rejected: "Rechazado",
};

export const paymentSchema = z.object({
  amount: z.coerce.number().positive("El monto debe ser mayor a cero"),
  currency: z.string().length(3, "Código ISO de 3 letras"),
  /**
   * La tasa **del voucher**: 3.80 soles por dólar. Se divide, no se multiplica. Debe ser
   * exactamente 1 cuando el abono es en la moneda de la reserva — lo valida también el backend,
   * porque cualquier otro valor descuadraría el saldo sin que nadie lo note.
   */
  exchangeRate: z.coerce
    .number()
    .positive("El tipo de cambio debe ser mayor a cero"),
  paymentDate: z.string().min(1, "La fecha es obligatoria"),
  method: z.string().min(1, "Elige la forma de pago"),
  reference: z.string().trim().max(255).optional(),
});

export type PaymentFormValues = z.infer<typeof paymentSchema>;

export const holderSchema = z.object({
  fullName: z.string().trim().min(1, "El nombre es obligatorio").max(255),
  assignedAmount: z.coerce.number().positive("El monto debe ser mayor a cero"),
});

export type HolderFormValues = z.infer<typeof holderSchema>;

/** Hoy en formato `datetime-local`, que es lo que espera el input. */
export function nowForInput() {
  const now = new Date();
  const offset = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offset).toISOString().slice(0, 16);
}

export function emptyPayment(currency: string): PaymentFormValues {
  return {
    amount: 0,
    currency,
    exchangeRate: 1,
    paymentDate: nowForInput(),
    method: "Cash",
    reference: "",
  };
}

/** Pasa un movimiento existente al formulario: la fecha vuelve a formato `datetime-local`. */
export function toPaymentForm(payment: {
  amount: number | string;
  currency: string;
  exchangeRate: number | string;
  paymentDate: string;
  method: string;
  reference: string | null;
}): PaymentFormValues {
  const date = new Date(payment.paymentDate);
  const offset = date.getTimezoneOffset() * 60_000;

  return {
    amount: Number(payment.amount),
    currency: payment.currency,
    exchangeRate: Number(payment.exchangeRate),
    paymentDate: new Date(date.getTime() - offset).toISOString().slice(0, 16),
    method: payment.method,
    reference: payment.reference ?? "",
  };
}

/** Lo que de verdad descuenta deuda: el equivalente en la moneda de la reserva. */
export function toConverted(amount: number, exchangeRate: number) {
  if (!Number.isFinite(amount) || !Number.isFinite(exchangeRate)) return null;
  if (exchangeRate <= 0) return null;
  return Math.round((amount / exchangeRate) * 100) / 100;
}
