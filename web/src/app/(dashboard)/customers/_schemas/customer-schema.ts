import { z } from "zod";

import type { components } from "@/lib/api-types";

const documentTypes = ["RUC", "DNI", "PASSPORT"] as const;

export const customerSchema = z
  .object({
    businessName: z
      .string()
      .trim()
      .min(1, "El nombre es obligatorio")
      .max(255, "El nombre no puede superar 255 caracteres"),
    languageId: z.string().uuid("Selecciona un idioma"),
    documentType: z.enum(documentTypes).or(z.literal("")).optional(),
    documentNumber: z.string().trim().max(50).optional(),
    phone: z.string().trim().max(50).optional(),
    email: z
      .string()
      .trim()
      .max(255)
      .refine((v) => v === "" || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v), {
        message: "El correo no es válido",
      })
      .optional(),
    addressLine: z.string().trim().max(500).optional(),
  })
  .superRefine((values, ctx) => {
    if (!values.documentType) {
      ctx.addIssue({
        code: "custom",
        message: "El tipo de documento es obligatorio",
        path: ["documentType"],
      });
    }
    if (!values.documentNumber?.trim()) {
      ctx.addIssue({
        code: "custom",
        message: "El número de documento es obligatorio",
        path: ["documentNumber"],
      });
    }
  });

export type CustomerFormValues = z.infer<typeof customerSchema>;

function emptyToNull(value: string | undefined) {
  const trimmed = value?.trim() ?? "";
  return trimmed === "" ? null : trimmed;
}

function toPeoplePayload(values: CustomerFormValues) {
  const kind = values.documentType === "RUC" ? "Legal" : "Natural";
  const phone = emptyToNull(values.phone);
  const email = emptyToNull(values.email);
  const addressLine = emptyToNull(values.addressLine);

  return {
    kind,
    displayName: values.businessName.trim(),
    languageId: values.languageId,
    documentType: emptyToNull(values.documentType),
    documentNumber: emptyToNull(values.documentNumber),
    phones: phone
      ? [{ number: phone, type: "Mobile" as const, isPrimary: true }]
      : [],
    emails: email ? [{ email, type: "Work" as const, isPrimary: true }] : [],
    addresses: addressLine
      ? [
          {
            line: addressLine,
            label: null,
            reference: null,
            postalCode: null,
            ubigeoSunat: null,
            isDefault: true,
            isDocumentAddress: kind === "Legal",
          },
        ]
      : [],
  };
}

export function toCreateCustomerBody(
  values: CustomerFormValues,
): components["schemas"]["CreateCustomerRequest"] {
  return toPeoplePayload(values);
}

export function toUpdateCustomerBody(
  values: CustomerFormValues,
): components["schemas"]["UpdateCustomerRequest"] {
  return toPeoplePayload(values);
}
