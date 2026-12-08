import { z } from "zod";
import type { components } from "@/lib/api-types";

export const BILLING_UNIT_OPTIONS = [
  { value: "PER_PERSON", label: "Por persona" },
  { value: "PER_LOT", label: "Lote (monto cerrado por grupo)" },
  { value: "PER_ROOM_NIGHT", label: "Por habitación-noche (hotel)" },
  { value: "PER_NIGHT_FLAT", label: "Por noche flat (Airbnb)" },
  { value: "PER_VEHICLE_TRIP", label: "Por vehículo-tramo" },
  { value: "FREE", label: "Gratis" },
] as const;

const FREE = "FREE";

const BILLING_UNIT_HELP: Record<string, string> = {
  PER_PERSON: "Precio por persona. En venta la cantidad se setea a los pax.",
  PER_LOT: "Monto cerrado por grupo (ej. menú grupal): se divide entre pax.",
  PER_ROOM_NIGHT:
    "Hotel: precio × habitaciones × noches (ej. 2 hab × 3 noches = 6).",
  PER_NIGHT_FLAT: "Airbnb: precio flat × noches, se divide entre pax.",
  PER_VEHICLE_TRIP: "Transporte privado: precio × tramos, se divide entre pax.",
  FREE: "Costo gratuito: no requiere cantidad, precio ni moneda.",
};

export function billingUnitHelp(unit: string): string {
  return BILLING_UNIT_HELP[unit] ?? "";
}

const QUANTITY_BILLING_UNITS = new Set([
  "PER_ROOM_NIGHT",
  "PER_NIGHT_FLAT",
  "PER_VEHICLE_TRIP",
]);

/** Solo las unidades compuestas (noches, habitaciones, tramos) piden cantidad al usuario. */
export function requiresQuantityInput(unit: string): boolean {
  return QUANTITY_BILLING_UNITS.has(unit);
}

export const BILLING_UNIT_LABELS: Record<string, string> = Object.fromEntries(
  BILLING_UNIT_OPTIONS.map((opt) => [opt.value, opt.label]),
);

export const itineraryCostSchema = z
  .object({
    serviceId: z.string().uuid("Selecciona un servicio"),
    supplierId: z.string().uuid().optional().or(z.literal("")),
    billingUnit: z.enum(
      [
        "PER_PERSON",
        "PER_LOT",
        "PER_ROOM_NIGHT",
        "PER_NIGHT_FLAT",
        "PER_VEHICLE_TRIP",
        "FREE",
      ],
      { message: "La unidad comercial es obligatoria" },
    ),
    quantity: z.coerce
      .number()
      .gt(0, "La cantidad debe ser mayor a 0")
      .optional()
      .or(z.literal("")),
    unitPrice: z.coerce
      .number()
      .min(0, "El precio no puede ser negativo")
      .optional()
      .or(z.literal("")),
    currencyId: z.string().uuid().optional().or(z.literal("")),
  })
  // Gratis no factura: cantidad, precio y moneda ni se muestran ni se envían. El resto exige
  // precio y moneda; la cantidad solo aplica a unidades compuestas (noches/habitaciones/tramos).
  .superRefine((data, ctx) => {
    if (data.billingUnit === FREE) return;

    if (
      requiresQuantityInput(data.billingUnit) &&
      (data.quantity === "" || data.quantity === undefined)
    ) {
      ctx.addIssue({
        code: "custom",
        message: "La cantidad es obligatoria",
        path: ["quantity"],
      });
    }
    if (data.unitPrice === "" || data.unitPrice === undefined) {
      ctx.addIssue({
        code: "custom",
        message: "El precio unitario es obligatorio",
        path: ["unitPrice"],
      });
    }
    if (!data.currencyId) {
      ctx.addIssue({
        code: "custom",
        message: "Selecciona una moneda",
        path: ["currencyId"],
      });
    }
  });

export type ItineraryCostFormValues = z.infer<typeof itineraryCostSchema>;

function normalizeSupplierId(
  value: ItineraryCostFormValues["supplierId"],
): string | null {
  return value ? value : null;
}

function normalizeQuantity(values: ItineraryCostFormValues): number {
  if (!requiresQuantityInput(values.billingUnit)) return 1;
  return Number(values.quantity) || 1;
}

function normalizeUnitPrice(values: ItineraryCostFormValues): number | null {
  if (values.billingUnit === FREE) return null;
  if (values.unitPrice === "" || values.unitPrice === undefined) return null;
  return Number(values.unitPrice);
}

function normalizeCurrencyId(values: ItineraryCostFormValues): string | null {
  if (values.billingUnit === FREE) return null;
  return values.currencyId || null;
}

export function toCreateItineraryCostBody(
  values: ItineraryCostFormValues,
): components["schemas"]["CreateItineraryCostRequest"] {
  return {
    serviceId: values.serviceId,
    supplierId: normalizeSupplierId(values.supplierId),
    billingUnit: values.billingUnit,
    quantity: normalizeQuantity(values),
    unitPrice: normalizeUnitPrice(values),
    currencyId: normalizeCurrencyId(values),
  };
}

export function toUpdateItineraryCostBody(
  values: ItineraryCostFormValues,
): components["schemas"]["UpdateItineraryCostRequest"] {
  return {
    serviceId: values.serviceId,
    supplierId: normalizeSupplierId(values.supplierId),
    billingUnit: values.billingUnit,
    quantity: normalizeQuantity(values),
    unitPrice: normalizeUnitPrice(values),
    currencyId: normalizeCurrencyId(values),
  };
}
