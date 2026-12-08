import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * Espeja Language.NormalizeCode del backend: subtag de idioma en minúscula, subtag de región
 * en mayúscula. 'PT-br', 'pt-br' y 'PT-BR' devuelven los tres 'pt-BR'.
 * A diferencia de monedas, NO se puede usar .toUpperCase(): el casing tiene que coincidir con
 * TranslatableRegistry del módulo I18n.
 */
export function normalizeLanguageCode(raw: string): string {
  const trimmed = raw.trim();
  const dash = trimmed.indexOf("-");
  if (dash < 0) return trimmed.toLowerCase();
  return `${trimmed.slice(0, dash).toLowerCase()}-${trimmed.slice(dash + 1).toUpperCase()}`;
}

export const languageSchema = z.object({
  code: z
    .string()
    .trim()
    .min(1, "El código es obligatorio")
    .max(5, "El código no puede superar 5 caracteres")
    .transform(normalizeLanguageCode)
    .refine(
      (value) => /^[a-z]{2}(-[A-Z]{2})?$/.test(value),
      "El código debe ser ISO 639-1 / BCP 47, como 'es', 'en' o 'pt-BR'.",
    ),
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(50, "El nombre no puede superar 50 caracteres"),
});

export type LanguageFormValues = z.infer<typeof languageSchema>;

export function toCreateLanguageBody(
  values: LanguageFormValues,
): components["schemas"]["CreateLanguageRequest"] {
  return {
    code: normalizeLanguageCode(values.code),
    name: values.name.trim(),
  };
}

/** El backend sólo acepta el nombre: el código es clave de negocio inmutable. */
export function toUpdateLanguageBody(
  values: LanguageFormValues,
): components["schemas"]["UpdateLanguageRequest"] {
  return {
    name: values.name.trim(),
  };
}
