import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste el nombre. catalog.recommendations no tiene columnas de texto.
 */
export const NAME_MAX_LENGTH = 2000;

export const recommendationSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      NAME_MAX_LENGTH,
      `El nombre no puede superar ${NAME_MAX_LENGTH} caracteres`,
    ),
});

export type RecommendationFormValues = z.infer<typeof recommendationSchema>;

export function toCreateRecommendationBody(
  values: RecommendationFormValues,
): components["schemas"]["CreateRecommendationRequest"] {
  return { name: values.name.trim() };
}

export function toUpdateRecommendationBody(
  values: RecommendationFormValues,
): components["schemas"]["UpdateRecommendationRequest"] {
  return { name: values.name.trim() };
}
