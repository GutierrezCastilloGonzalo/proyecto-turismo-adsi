import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste el nombre. catalog.destinations no tiene columnas de texto.
 */
export const NAME_MAX_LENGTH = 2000;

export const destinationSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      NAME_MAX_LENGTH,
      `El nombre no puede superar ${NAME_MAX_LENGTH} caracteres`,
    ),
});

export type DestinationFormValues = z.infer<typeof destinationSchema>;

export function toCreateDestinationBody(
  values: DestinationFormValues,
): components["schemas"]["CreateDestinationRequest"] {
  return { name: values.name.trim() };
}

export function toUpdateDestinationBody(
  values: DestinationFormValues,
): components["schemas"]["UpdateDestinationRequest"] {
  return { name: values.name.trim() };
}
