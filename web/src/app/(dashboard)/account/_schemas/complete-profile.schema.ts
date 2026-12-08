import { z } from "zod";

import type { components } from "@/lib/api-types";

const documentTypes = ["DNI", "PASSPORT"] as const;

export const completeProfileSchema = z
  .object({
    firstName: z
      .string()
      .trim()
      .min(1, "El nombre es obligatorio")
      .max(255, "Máximo 255 caracteres"),
    firstLastName: z.string().trim().max(100, "Máximo 100 caracteres"),
    secondLastName: z.string().trim().max(100, "Máximo 100 caracteres"),
    documentType: z.enum(documentTypes),
    documentNumber: z.string().trim().min(1, "El documento es obligatorio"),
  })
  .superRefine((values, ctx) => {
    if (values.documentType === "DNI") {
      const digits = values.documentNumber.replace(/\D/g, "");
      if (digits.length !== 8) {
        ctx.addIssue({
          code: "custom",
          message: "El DNI debe tener 8 dígitos",
          path: ["documentNumber"],
        });
      }
    }
  });

export type CompleteProfileFormValues = z.infer<typeof completeProfileSchema>;

export function toCompleteProfileBody(
  values: CompleteProfileFormValues,
): components["schemas"]["CompleteProfileRequest"] {
  return {
    firstName: values.firstName.trim(),
    firstLastName: values.firstLastName.trim() || null,
    secondLastName: values.secondLastName.trim() || null,
    documentType: values.documentType,
    documentNumber: values.documentNumber.trim(),
  };
}
