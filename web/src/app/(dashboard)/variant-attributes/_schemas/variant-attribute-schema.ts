import { z } from "zod";
import type { components } from "@/lib/api-types";

/**
 * Ejes y valores comparten forma: `code` es la clave estable que guarda la
 * tabla y `name` lo que ve el asesor, que vive en traducciones. Por eso un
 * solo esquema sirve para los dos.
 */
export const variantAttributeSchema = z.object({
  code: z
    .string()
    .trim()
    .min(1, "El código es obligatorio")
    .max(50)
    .regex(
      /^[A-Z0-9_]+$/,
      "Sólo mayúsculas, números y guion bajo (ej. TIPO_PASAJERO)",
    ),
  name: z.string().trim().min(1, "El nombre es obligatorio").max(200),
});

export type VariantAttributeFormValues = z.infer<typeof variantAttributeSchema>;

export function toVariantAttributeBody(
  values: VariantAttributeFormValues,
): components["schemas"]["UpdateVariantAttributeRequest"] {
  return {
    code: values.code.trim(),
    name: values.name.trim(),
  };
}

export { toCodeCase } from "@/lib/code-case";
