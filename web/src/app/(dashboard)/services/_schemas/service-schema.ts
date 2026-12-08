import { z } from "zod";

import type { components } from "@/lib/api-types";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste el nombre. catalog.services no tiene columnas de texto.
 */
export const NAME_MAX_LENGTH = 2000;

export const SERVICE_TYPE_OPTIONS = [
  { value: "TRANSPORT", label: "Transporte" },
  { value: "TICKET", label: "Boleto / entrada" },
  { value: "GUIDE", label: "Guiado" },
  { value: "MEAL", label: "Alimentación" },
  { value: "LODGING", label: "Hospedaje" },
  { value: "OTHER", label: "Otro" },
] as const;

const SERVICE_TYPE_HELP: Record<string, string> = {
  TRANSPORT:
    "Bus, van, traslados: se costea por vehículo-tramo, lote o persona.",
  TICKET: "Entradas y boletos: por persona o lote.",
  GUIDE: "Guiado: lote cerrado o por persona.",
  MEAL: "Almuerzos, menús: por persona o lote cerrado.",
  LODGING: "Hotel (habitación-noche) o Airbnb (noche flat).",
  OTHER: "Acepta todas las unidades. Tipalo cuando sepas qué es.",
};

export function serviceTypeHelp(unit: string): string {
  return SERVICE_TYPE_HELP[unit] ?? "";
}

export const SERVICE_TYPE_LABELS: Record<string, string> = Object.fromEntries(
  SERVICE_TYPE_OPTIONS.map((opt) => [opt.value, opt.label]),
);

export const serviceSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "El nombre es obligatorio")
    .max(
      NAME_MAX_LENGTH,
      `El nombre no puede superar ${NAME_MAX_LENGTH} caracteres`,
    ),
  serviceType: z.enum(
    ["TRANSPORT", "TICKET", "GUIDE", "MEAL", "LODGING", "OTHER"],
    { message: "El tipo es obligatorio" },
  ),
});

export type ServiceFormValues = z.infer<typeof serviceSchema>;

export function toCreateServiceBody(
  values: ServiceFormValues,
): components["schemas"]["CreateServiceRequest"] {
  return { name: values.name.trim(), serviceType: values.serviceType };
}

export function toUpdateServiceBody(
  values: ServiceFormValues,
): components["schemas"]["UpdateServiceRequest"] {
  return { name: values.name.trim(), serviceType: values.serviceType };
}
