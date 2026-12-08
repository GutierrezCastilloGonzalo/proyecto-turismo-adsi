import { z } from "zod";
import type { components } from "@/lib/api-types";

export const createExchangeRateSchema = z
  .object({
    rateDate: z
      .string()
      .min(1, "La fecha es requerida")
      .regex(/^\d{4}-\d{2}-\d{2}$/, "Formato de fecha inválido (YYYY-MM-DD)"),
    baseCurrencyId: z.string().uuid("Seleccione una moneda base válida"),
    targetCurrencyId: z.string().uuid("Seleccione una moneda destino válida"),
    buyRate: z.coerce
      .number({ invalid_type_error: "El precio de compra debe ser un número" })
      .positive("El precio de compra debe ser mayor a 0"),
    sellRate: z.coerce
      .number({ invalid_type_error: "El precio de venta debe ser un número" })
      .positive("El precio de venta debe ser mayor a 0"),
  })
  .refine((data) => data.baseCurrencyId !== data.targetCurrencyId, {
    message: "La moneda base y la moneda destino no pueden ser iguales",
    path: ["targetCurrencyId"],
  });

export type CreateExchangeRateFormValues = z.infer<
  typeof createExchangeRateSchema
>;

export const updateExchangeRateSchema = z.object({
  buyRate: z.coerce
    .number({ invalid_type_error: "El precio de compra debe ser un número" })
    .positive("El precio de compra debe ser mayor a 0"),
  sellRate: z.coerce
    .number({ invalid_type_error: "El precio de venta debe ser un número" })
    .positive("El precio de venta debe ser mayor a 0"),
});

export type UpdateExchangeRateFormValues = z.infer<
  typeof updateExchangeRateSchema
>;

export function toCreateExchangeRateBody(
  values: CreateExchangeRateFormValues,
): components["schemas"]["CreateExchangeRateRequest"] {
  return {
    rateDate: values.rateDate,
    baseCurrencyId: values.baseCurrencyId,
    targetCurrencyId: values.targetCurrencyId,
    buyRate: values.buyRate,
    sellRate: values.sellRate,
  };
}

export function toUpdateExchangeRateBody(
  values: UpdateExchangeRateFormValues,
): components["schemas"]["UpdateExchangeRateRequest"] {
  return {
    buyRate: values.buyRate,
    sellRate: values.sellRate,
  };
}
