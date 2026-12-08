import { z } from "zod";

import type { components } from "@/lib/api-types";

const documentTypes = ["RUC", "DNI", "PASSPORT"] as const;

export const supplierSchema = z
  .object({
    businessName: z
      .string()
      .trim()
      .min(1, "El nombre es obligatorio")
      .max(255, "El nombre no puede superar 255 caracteres"),
    categoryId: z.string().uuid("Selecciona una categoría"),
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
    const hasType = Boolean(values.documentType);
    const hasNumber = Boolean(values.documentNumber?.trim());
    if (hasType !== hasNumber) {
      ctx.addIssue({
        code: "custom",
        message: "Tipo y número de documento deben ir juntos",
        path: hasType ? ["documentNumber"] : ["documentType"],
      });
    }
  });

export type SupplierFormValues = z.infer<typeof supplierSchema>;

function emptyToNull(value: string | undefined) {
  const trimmed = value?.trim() ?? "";
  return trimmed === "" ? null : trimmed;
}

function toPeoplePayload(values: SupplierFormValues) {
  const kind = values.documentType === "RUC" ? "Legal" : "Natural";
  const phone = emptyToNull(values.phone);
  const email = emptyToNull(values.email);
  const addressLine = emptyToNull(values.addressLine);

  return {
    kind,
    displayName: values.businessName.trim(),
    categoryId: values.categoryId,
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

export function toCreateSupplierBody(
  values: SupplierFormValues,
): components["schemas"]["CreateSupplierRequest"] {
  return toPeoplePayload(values);
}

export function toUpdateSupplierBody(
  values: SupplierFormValues,
): components["schemas"]["UpdateSupplierRequest"] {
  return toPeoplePayload(values);
}
