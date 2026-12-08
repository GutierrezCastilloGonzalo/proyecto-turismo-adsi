import { z } from "zod";

import type { components } from "@/lib/api-types";

import { TEXT_MAX_LENGTH } from "./tour-schema";

export const DUPLICATE_TOUR_SECTIONS = [
  {
    key: "details",
    label: "Datos y traducciones",
    description: "Nombre, descripción, duración y todos los idiomas cargados.",
    required: true,
  },
  {
    key: "itinerary",
    label: "Itinerario y costos",
    description: "Días, relatos y costos de proveedores.",
    required: false,
  },
  {
    key: "classification",
    label: "Clasificación",
    description: "Categorías, destinos y etiquetas.",
    required: false,
  },
  {
    key: "services",
    label: "Servicios",
    description: "Servicios vinculados y cuáles están incluidos.",
    required: false,
  },
  {
    key: "recommendations",
    label: "Recomendaciones",
    description: "Recomendaciones vinculadas.",
    required: false,
  },
  {
    key: "images",
    label: "Imágenes",
    description: "Galería, portada, orden y textos alternativos.",
    required: false,
  },
  {
    key: "pricing",
    label: "Precios",
    description: "Ejes, variantes, tramos y tarifario.",
    required: false,
  },
] as const;

export type DuplicateTourSection =
  (typeof DUPLICATE_TOUR_SECTIONS)[number]["key"];

export const duplicateTourSchema = z.object({
  name: z
    .string()
    .trim()
    .max(
      TEXT_MAX_LENGTH,
      `El nombre no puede superar ${TEXT_MAX_LENGTH} caracteres`,
    )
    .optional(),
  sections: z
    .array(z.string())
    .min(1, "Selecciona al menos la sección de datos")
    .refine(
      (sections) => sections.includes("details"),
      "La sección de datos siempre se copia",
    ),
});

export type DuplicateTourFormValues = z.infer<typeof duplicateTourSchema>;

export function duplicateTourDefaults(): DuplicateTourFormValues {
  return {
    name: "",
    sections: DUPLICATE_TOUR_SECTIONS.map((section) => section.key),
  };
}

export function toDuplicateTourBody(
  values: DuplicateTourFormValues,
): components["schemas"]["DuplicateTourRequest"] {
  return {
    name: values.name?.trim() ? values.name.trim() : null,
    sections: values.sections,
  };
}
