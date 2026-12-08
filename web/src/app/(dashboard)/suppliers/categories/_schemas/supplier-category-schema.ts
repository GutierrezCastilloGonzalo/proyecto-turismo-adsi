import { z } from "zod";

import type { components } from "@/lib/api-types";

const colorHexSchema = z
  .string()
  .trim()
  .refine(
    (value) => value === "" || /^#[0-9A-Fa-f]{6}$/.test(value),
    "El color debe tener formato #RRGGBB",
  )
  .nullable()
  .optional();

export const supplierCategorySchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(150, "El nombre no puede superar 150 caracteres"),
  colorHex: colorHexSchema,
});

export type SupplierCategoryFormValues = z.infer<typeof supplierCategorySchema>;

export function toCreateSupplierCategoryBody(
  values: SupplierCategoryFormValues,
): components["schemas"]["CreateSupplierCategoryRequest"] {
  return {
    name: values.name.trim(),
    colorHex: values.colorHex?.trim() || null,
  };
}

export function toUpdateSupplierCategoryBody(
  values: SupplierCategoryFormValues,
): components["schemas"]["UpdateSupplierCategoryRequest"] {
  return {
    name: values.name.trim(),
    colorHex: values.colorHex?.trim() || null,
  };
}
