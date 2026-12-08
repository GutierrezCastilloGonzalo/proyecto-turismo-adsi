import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste title y description. No hay columnas de texto en catalog.itineraries.
 */
export const TEXT_MAX_LENGTH = 2000;
export const RICH_TEXT_MAX_STORED_LENGTH = 10000;

/**
 * El día repetido no se valida acá: sólo el servidor sabe qué días tiene el tour,
 * y duplicar esa lista en el cliente sería una segunda fuente de verdad. El 409
 * lo muestra el formulario sobre el campo del día.
 */
export const itinerarySchema = z.object({
  dayNumber: z
    .number({ message: "El día es obligatorio" })
    .int("El día debe ser un número entero")
    .min(1, "El día debe ser mayor a cero"),
  title: z
    .string()
    .trim()
    .min(1, "El título es obligatorio")
    .max(
      TEXT_MAX_LENGTH,
      `El título no puede superar ${TEXT_MAX_LENGTH} caracteres`,
    ),
  description: z
    .string()
    .trim()
    // El relato es HTML: el API admite 10.000 almacenados y 2.000 visibles (lo cuenta el editor).
    .max(RICH_TEXT_MAX_STORED_LENGTH, "El relato es demasiado largo")
    .optional(),
});

export type ItineraryFormValues = z.infer<typeof itinerarySchema>;

/** Vacío se manda como null: el backend interpreta el blanco como "borrar la fila". */
function normalizeDescription(value: string | undefined): string | null {
  const trimmed = value?.trim();
  return trimmed ? trimmed : null;
}

export function toCreateItineraryBody(
  values: ItineraryFormValues,
): components["schemas"]["CreateItineraryRequest"] {
  return {
    dayNumber: values.dayNumber,
    title: values.title.trim(),
    description: normalizeDescription(values.description),
  };
}

export function toUpdateItineraryBody(
  values: ItineraryFormValues,
): components["schemas"]["UpdateItineraryRequest"] {
  return {
    dayNumber: values.dayNumber,
    title: values.title.trim(),
    description: normalizeDescription(values.description),
  };
}
