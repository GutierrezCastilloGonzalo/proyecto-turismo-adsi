import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste el nombre. catalog.tour_categories no tiene columnas de texto.
 */
export const NAME_MAX_LENGTH = 2000;

export const tourCategorySchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      NAME_MAX_LENGTH,
      `El nombre no puede superar ${NAME_MAX_LENGTH} caracteres`,
    ),
});

export type TourCategoryFormValues = z.infer<typeof tourCategorySchema>;

export function toCreateTourCategoryBody(
  values: TourCategoryFormValues,
): components["schemas"]["CreateTourCategoryRequest"] {
  return { name: values.name.trim() };
}

export function toUpdateTourCategoryBody(
  values: TourCategoryFormValues,
): components["schemas"]["UpdateTourCategoryRequest"] {
  return { name: values.name.trim() };
}
