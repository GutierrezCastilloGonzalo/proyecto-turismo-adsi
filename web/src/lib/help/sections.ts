import type { HelpSection } from "./types";

export const SECTION_HELP = {
  "booking.items-band": {
    title: "Paquete de la Reserva",
    summary:
      "Aquí armas el paquete comercial del cliente combinando uno o más tours con sus variantes.",
    steps: [
      "Haz clic en 'Agregar tour' para elegir el tour, la variante tarifaria (ej. hotel/tren) y la fecha del servicio.",
      "Al agregar un tour, se congelan automáticamente su precio, itinerario, servicios y recomendaciones en el idioma de la reserva.",
    ],
    tip: "Si eliminas una línea de tour, el sistema limpiará también los días de itinerario, servicios y recomendaciones que provenían de ese tour.",
  },
  "variant-attribute.values": {
    title: "Valores del Eje de Variación",
    summary:
      "Opciones concretas dentro de este eje (por ejemplo, si el eje es 'Categoría de Hotel', sus valores son '3 Estrellas', '4 Estrellas', '5 Estrellas').",
    steps: [
      "Crea cada valor con su nombre traducido y orden de aparición.",
      "Luego, dentro de la ficha de un Tour (Precios → Tarifario → Paso 2), podrás elegir cuáles de estos valores aplican a ese tour.",
    ],
  },
} as const satisfies Record<string, HelpSection>;

export type SectionHelpKey = keyof typeof SECTION_HELP;
