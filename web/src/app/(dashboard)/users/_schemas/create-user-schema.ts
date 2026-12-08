import { z } from "zod";

import type { components } from "@/lib/api-types";

const documentTypes = ["DNI", "PASSPORT"] as const;

export const createUserSchema = z
  .object({
    email: z.string().email("Correo electrónico inválido"),
    password: z
      .string()
      .min(8, "La contraseña debe tener al menos 8 caracteres"),
    roleIds: z
      .array(z.string().uuid())
      .min(1, "Debes seleccionar al menos un rol"),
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

export type CreateUserFormValues = z.infer<typeof createUserSchema>;

export function toCreatePanelUserBody(
  values: CreateUserFormValues,
): components["schemas"]["CreatePanelUserRequest"] {
  return {
    email: values.email.trim(),
    password: values.password,
    roleIds: values.roleIds,
    firstName: values.firstName.trim(),
    firstLastName: values.firstLastName.trim() || null,
    secondLastName: values.secondLastName.trim() || null,
    documentType: values.documentType,
    documentNumber: values.documentNumber.trim(),
  };
}
