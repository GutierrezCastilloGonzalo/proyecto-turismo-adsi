import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste el nombre. catalog.tags no tiene columnas de texto.
 */
export const NAME_MAX_LENGTH = 2000;

export const tagSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      NAME_MAX_LENGTH,
      `El nombre no puede superar ${NAME_MAX_LENGTH} caracteres`,
    ),
});

export type TagFormValues = z.infer<typeof tagSchema>;

export function toCreateTagBody(
  values: TagFormValues,
): components["schemas"]["CreateTagRequest"] {
  return { name: values.name.trim() };
}

export function toUpdateTagBody(
  values: TagFormValues,
): components["schemas"]["UpdateTagRequest"] {
  return { name: values.name.trim() };
}
