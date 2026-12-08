import { defineGuides } from "../define";

export const languagesGuides = defineGuides({
  "languages.list": {
    module: "Idiomas",
    title: "Idiomas del Sistema y Catálogo",
    summary:
      "Idiomas habilitados para traducir el catálogo (Tours, Itinerarios, Servicios, Recomendaciones) y congelar las reservas en el idioma del viajero.",
    steps: [
      "Verifica qué idiomas están activos en la agencia (ej. Español, Inglés, Portugués, Francés).",
      "Agrega un nuevo idioma con su código ISO para habilitar automáticamente su pestaña de traducción en todos los formularios del catálogo.",
    ],
    rules: [
      "Al agregar un tour a una reserva, el sistema busca el texto en el idioma de la reserva; si no existe traducción en ese idioma, usa el idioma principal como respaldo seguro.",
    ],
  },
  "languages.form": {
    module: "Idiomas",
    title: "Ficha de Idioma",
    summary: "Registro o edición de un idioma (código ISO y nombre).",
    steps: [
      "Ingresa el código estándar (ej. 'es', 'en', 'pt') y el nombre visible del idioma.",
    ],
  },
});
