import { z } from "zod";

import type { components } from "@/lib/api-types";

export const currencySchema = z.object({
  code: z
    .string()
    .trim()
    .toUpperCase()
    .regex(/^[A-Z]{3}$/, "El código debe ser 3 letras A-Z"),
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(50, "El nombre no puede superar 50 caracteres"),
  symbol: z
    .string()
    .trim()
    .min(1, "El símbolo es obligatorio")
    .max(5, "El símbolo no puede superar 5 caracteres"),
});

export type CurrencyFormValues = z.infer<typeof currencySchema>;

export function toCreateCurrencyBody(
  values: CurrencyFormValues,
): components["schemas"]["CreateCurrencyRequest"] {
  return {
    code: values.code.trim().toUpperCase(),
    name: values.name.trim(),
    symbol: values.symbol.trim(),
  };
}

export function toUpdateCurrencyBody(
  values: CurrencyFormValues,
): components["schemas"]["UpdateCurrencyRequest"] {
  return {
    name: values.name.trim(),
    symbol: values.symbol.trim(),
  };
}
