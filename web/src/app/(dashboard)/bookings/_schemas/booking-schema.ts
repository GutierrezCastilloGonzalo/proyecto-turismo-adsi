import { z } from "zod";
import type { components } from "@/lib/api-types";

export const BOOKING_NAME_MAX_LENGTH = 200;

/**
 * Nueva cabecera (refactor S7): sin nombre al crear (aparece con la primera
 * línea), PAX obligatorio, vendedor fijo (logueado) y cliente existente o
 * nuevo in-situ (nombre + email + teléfono).
 */
export const bookingSchema = z
  .object({
    name: z
      .string()
      .trim()
      .max(
        BOOKING_NAME_MAX_LENGTH,
        `El nombre no puede superar ${BOOKING_NAME_MAX_LENGTH} caracteres`,
      ),
    customerMode: z.enum(["existing", "new"]),
    customerId: z.string(),
    sellerId: z.string().optional(),
    newCustomerName: z.string().trim().max(255),
    newCustomerEmail: z.string().trim(),
    newCustomerPhone: z.string().trim().max(50),
    paxCount: z.coerce.number().int().min(1, "El PAX debe ser mayor a 0"),
    languageId: z.string().uuid("Selecciona un idioma válido"),
    travelDate: z
      .string()
      .regex(/^\d{4}-\d{2}-\d{2}$/, "Formato de fecha inválido (YYYY-MM-DD)")
      .or(z.literal("")),
    currencyId: z.string().uuid("Selecciona una moneda válida"),
  })
  .superRefine((v, ctx) => {
    if (v.customerMode === "existing" && !isUuid(v.customerId)) {
      ctx.addIssue({
        code: z.ZodIssueCode.custom,
        path: ["customerId"],
        message: "Selecciona un cliente válido",
      });
    }
    if (v.customerMode === "new") {
      if (!v.newCustomerName) {
        ctx.addIssue({
          code: z.ZodIssueCode.custom,
          path: ["newCustomerName"],
          message: "El nombre completo es obligatorio",
        });
      }
      if (v.newCustomerEmail && !isEmail(v.newCustomerEmail)) {
        ctx.addIssue({
          code: z.ZodIssueCode.custom,
          path: ["newCustomerEmail"],
          message: "El correo no es válido",
        });
      }
    }
  });

function isUuid(v: string) {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(
    v,
  );
}

function isEmail(v: string) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v);
}

export type BookingFormValues = z.infer<typeof bookingSchema>;

export function toCreateBookingBody(
  values: BookingFormValues,
): components["schemas"]["CreateBookingRequest"] {
  const isNew = values.customerMode === "new";
  return {
    customerId: isNew ? null : values.customerId,
    newCustomer: isNew
      ? {
          fullName: values.newCustomerName,
          email: values.newCustomerEmail || null,
          phone: values.newCustomerPhone || null,
        }
      : null,
    sellerId: values.sellerId || null,
    languageId: values.languageId,
    currencyId: values.currencyId,
    paxCount: values.paxCount,
    name: null,
    travelDate: values.travelDate || null,
  };
}

export function toUpdateBookingBody(
  values: BookingFormValues,
): components["schemas"]["UpdateBookingRequest"] {
  const isNew = values.customerMode === "new";
  return {
    customerId: isNew ? null : values.customerId,
    newCustomer: isNew
      ? {
          fullName: values.newCustomerName,
          email: values.newCustomerEmail || null,
          phone: values.newCustomerPhone || null,
        }
      : null,
    sellerId: null,
    languageId: values.languageId,
    currencyId: values.currencyId,
    paxCount: values.paxCount,
    name: values.name || null,
    travelDate: values.travelDate || null,
  };
}
