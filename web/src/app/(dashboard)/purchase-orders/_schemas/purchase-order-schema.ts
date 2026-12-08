import { z } from "zod";

import type { components } from "@/lib/api-types";

/** Topes del dominio (`PurchaseOrder`): se repiten acá para avisar antes del 400. */
export const NOTES_MAX_LENGTH = 2000;
export const CONFIRMATION_CODE_MAX_LENGTH = 100;
export const CANCELLATION_REASON_MAX_LENGTH = 500;

export const purchaseOrderDetailsSchema = z.object({
  notes: z
    .string()
    .trim()
    .max(NOTES_MAX_LENGTH, `Máximo ${NOTES_MAX_LENGTH} caracteres`),
  /** `yyyy-MM-dd` o vacío (sin vencimiento). */
  paymentDueDate: z.string(),
});

export type PurchaseOrderDetailsFormValues = z.infer<
  typeof purchaseOrderDetailsSchema
>;

export function toPurchaseOrderDetailsForm(order: {
  notes: string | null;
  paymentDueDate: string | null;
}): PurchaseOrderDetailsFormValues {
  return {
    notes: order.notes ?? "",
    paymentDueDate: order.paymentDueDate ?? "",
  };
}

/** La API reemplaza los dos campos: vacío viaja como null y los borra. */
export function toUpdatePurchaseOrderBody(
  values: PurchaseOrderDetailsFormValues,
): components["schemas"]["UpdatePurchaseOrderRequest"] {
  return {
    notes: values.notes.trim() || null,
    paymentDueDate: values.paymentDueDate || null,
  };
}
