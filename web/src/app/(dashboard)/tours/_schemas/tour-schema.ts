import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste name y description. No hay columnas de texto en catalog.tours.
 */
export const TEXT_MAX_LENGTH = 2000;

export const tourSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      TEXT_MAX_LENGTH,
      `El nombre no puede superar ${TEXT_MAX_LENGTH} caracteres`,
    ),
  description: z
    .string()
    .trim()
    .max(
      TEXT_MAX_LENGTH,
      `La descripción no puede superar ${TEXT_MAX_LENGTH} caracteres`,
    )
    .optional(),
  days: z
    .number({ message: "Los días son obligatorios" })
    .int("Los días deben ser un número entero")
    .min(1, "Los días deben ser mayores a cero"),
  nights: z
    .number({ message: "Las noches son obligatorias" })
    .int("Las noches deben ser un número entero")
    .min(0, "Las noches no pueden ser negativas"),
});

export type TourFormValues = z.infer<typeof tourSchema>;

/** Vacío se manda como null: el backend interpreta el blanco como "borrar la fila". */
function normalizeDescription(value: string | undefined): string | null {
  const trimmed = value?.trim();
  return trimmed ? trimmed : null;
}

export function toCreateTourBody(
  values: TourFormValues,
): components["schemas"]["CreateTourRequest"] {
  return {
    name: values.name.trim(),
    description: normalizeDescription(values.description),
    days: values.days,
    nights: values.nights,
  };
}

export function toUpdateTourBody(
  values: TourFormValues,
): components["schemas"]["UpdateTourRequest"] {
  return {
    name: values.name.trim(),
    description: normalizeDescription(values.description),
    days: values.days,
    nights: values.nights,
  };
}
