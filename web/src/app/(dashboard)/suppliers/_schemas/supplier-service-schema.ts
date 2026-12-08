import { z } from "zod";
import type { components } from "@/lib/api-types";

export const createSupplierServiceSchema = z.object({
  serviceId: z.string().uuid("Selecciona un servicio"),
  netCost: z.number().min(0, "El costo no puede ser negativo"),
  currencyId: z.string().uuid("Selecciona una moneda"),
});

export type CreateSupplierServiceFormValues = z.infer<
  typeof createSupplierServiceSchema
>;

export function toCreateSupplierServiceBody(values: {
  serviceId: string;
  netCost: string | number;
  currencyId: string;
}): components["schemas"]["CreateSupplierServiceRequest"] {
  return {
    serviceId: values.serviceId,
    netCost:
      typeof values.netCost === "string"
        ? Number(values.netCost)
        : values.netCost,
    currencyId: values.currencyId,
  };
}
