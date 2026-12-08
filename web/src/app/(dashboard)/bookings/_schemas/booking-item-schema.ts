import { z } from "zod";
import type { components } from "@/lib/api-types";

/**
 * Una línea es una variante del tour. La variante no se elige por id: se manda
 * la combinación de valores y el backend la materializa si hace falta, que es
 * lo mismo que hace el cotizador.
 */
export const bookingItemSchema = z.object({
  tourAttributeValueIds: z.array(z.string().uuid()),
  /** Ejes en modo `Never`: no cambian el precio, se congelan en la línea. */
  optionalValueIds: z.array(z.string().uuid()),
  quantity: z.coerce.number().int().min(1, "La cantidad debe ser al menos 1"),
});

export type BookingItemFormValues = z.infer<typeof bookingItemSchema>;

export const EMPTY_BOOKING_ITEM: BookingItemFormValues = {
  tourAttributeValueIds: [],
  optionalValueIds: [],
  quantity: 1,
};

export function toAddBookingItemBody(
  values: BookingItemFormValues,
  tourId: string,
): components["schemas"]["AddBookingItemRequest"] {
  return {
    tourId,
    tourAttributeValueIds: values.tourAttributeValueIds,
    optionalValueIds: values.optionalValueIds.length
      ? values.optionalValueIds
      : null,
    quantity: values.quantity,
  };
}
