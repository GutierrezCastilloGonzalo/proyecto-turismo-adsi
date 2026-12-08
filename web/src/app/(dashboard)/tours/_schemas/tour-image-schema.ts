import { z } from "zod";

import {
  buildAcceptAttribute,
  formatConfigCaption,
  getFileConfig,
  maxCountOf,
  validateAgainstConfig,
} from "@/lib/file-configs";

/**
 * 2000 es el ancho de i18n.entity_translations.value, que es donde el backend
 * persiste altText. No hay columnas de texto en catalog.tour_images.
 */
export const ALT_TEXT_MAX_LENGTH = 2000;

/**
 * La config que el back declara en `TourImage.File`. De acá salen el tope de
 * tamaño, los MIME aceptados y el tope de imágenes por tour: los tres estaban
 * escritos a mano con comentarios que decían "espeja el backend", y espejar a
 * mano funciona hasta que uno de los dos lados cambia. Cuando eso pasaba, nada
 * rompía: el panel simplemente ofrecía lo que el servidor ya rechazaba.
 */
const TOUR_IMAGE_CONFIG = getFileConfig("TourImage.File");

/** Valor del atributo `accept` del input. */
export const ACCEPTED_IMAGE_TYPES_ATTRIBUTE =
  buildAcceptAttribute(TOUR_IMAGE_CONFIG);

/** Caption para el usuario: `"JPG, PNG, WebP, hasta 5 MB."` */
export const IMAGE_TYPES_CAPTION = formatConfigCaption(TOUR_IMAGE_CONFIG);

/**
 * Tope de imágenes por tour. Lo declara `[FileConfig].MaxCount` en `TourImage`,
 * aunque quien lo hace cumplir es el handler con `CountByTourAsync` —cada
 * imagen es su propia fila, no un elemento de una propiedad lista—.
 *
 * El fallback no debería alcanzarse: el back declara el tope hoy. Está para que
 * un catálogo sin `maxCount` no apague la validación en silencio y deje al
 * panel aceptando imágenes indefinidamente.
 */
export const MAX_IMAGES_PER_TOUR = maxCountOf(TOUR_IMAGE_CONFIG) ?? 20;

/**
 * Validación de cortesía, no una segunda fuente de verdad: el servidor valida
 * lo mismo contra el `[FileConfig]` —y además contra los bytes reales, que esto
 * no puede ver— y es el que manda. Acá sólo evita el viaje de ida y vuelta con
 * un archivo que ya se sabe que va a ser rechazado.
 * Devuelve el mensaje de error, o null si el archivo sirve.
 */
export function validateImageFile(file: File): string | null {
  return validateAgainstConfig(file, TOUR_IMAGE_CONFIG);
}

export const tourImageAltSchema = z.object({
  altText: z
    .string()
    .trim()
    .max(
      ALT_TEXT_MAX_LENGTH,
      `El texto alternativo no puede superar ${ALT_TEXT_MAX_LENGTH} caracteres`,
    )
    .optional(),
});

export type TourImageAltFormValues = z.infer<typeof tourImageAltSchema>;

/** Vacío se manda como null: el backend interpreta el blanco como "borrar la fila". */
export function toAltTextBody(values: TourImageAltFormValues): {
  altText: string | null;
} {
  const trimmed = values.altText?.trim();
  return { altText: trimmed ? trimmed : null };
}
