import { z } from "zod";

import type { components } from "@/lib/api-types";

const documentTypes = ["DNI", "PASSPORT"] as const;

export const sellerSchema = z
  .object({
    businessName: z
      .string()
      .trim()
      .min(1, "El nombre es obligatorio")
      .max(255, "El nombre no puede superar 255 caracteres"),
    accountId: z.string().uuid().or(z.literal("")).optional(),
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

export type SellerFormValues = z.infer<typeof sellerSchema>;

function emptyToNull(value: string | undefined) {
  const trimmed = value?.trim() ?? "";
  return trimmed === "" ? null : trimmed;
}

function toPeoplePayload(values: SellerFormValues) {
  const phone = emptyToNull(values.phone);
  const email = emptyToNull(values.email);
  const addressLine = emptyToNull(values.addressLine);
  const accountId = emptyToNull(values.accountId);

  return {
    displayName: values.businessName.trim(),
    documentType: emptyToNull(values.documentType),
    documentNumber: emptyToNull(values.documentNumber),
    accountId,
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
            isDocumentAddress: false,
          },
        ]
      : [],
  };
}

export function toCreateSellerBody(
  values: SellerFormValues,
): components["schemas"]["CreateSellerRequest"] {
  return toPeoplePayload(values);
}

export function toUpdateSellerBody(
  values: SellerFormValues,
): components["schemas"]["UpdateSellerRequest"] {
  return toPeoplePayload(values);
}
