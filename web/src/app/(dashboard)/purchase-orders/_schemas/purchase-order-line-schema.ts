import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * `numeric(12,2)` en la base: hasta 10 enteros y 2 decimales. Se valida sobre
 * el texto tipeado y no sobre el número, porque `0.29 * 100` no da 29 en coma
 * flotante.
 */
const DECIMAL_12_2 = /^\d{1,10}(\.\d{1,2})?$/;

export const purchaseOrderLineSchema = z.object({
  quantity: z
    .string()
    .trim()
    .regex(DECIMAL_12_2, "Hasta 10 enteros y 2 decimales")
    .refine((value) => Number(value) > 0, "La cantidad debe ser mayor a 0"),
  unitPrice: z
    .string()
    .trim()
    .regex(DECIMAL_12_2, "Hasta 10 enteros y 2 decimales"),
});

export type PurchaseOrderLineFormValues = z.infer<
  typeof purchaseOrderLineSchema
>;

export function toPurchaseOrderLineForm(line: {
  quantity: number | string;
  unitPrice: number | string;
}): PurchaseOrderLineFormValues {
  return {
    quantity: String(Number(line.quantity)),
    unitPrice: Number(line.unitPrice).toFixed(2),
  };
}

export function toUpdatePurchaseOrderLineBody(
  values: PurchaseOrderLineFormValues,
): components["schemas"]["UpdatePurchaseOrderLineRequest"] {
  return {
    quantity: Number(values.quantity),
    unitPrice: Number(values.unitPrice),
  };
}
