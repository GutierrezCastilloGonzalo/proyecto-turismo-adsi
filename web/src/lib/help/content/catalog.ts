import { defineGuides } from "../define";

export const catalogGuides = defineGuides({
  "services.list": {
    module: "Servicios (Catálogo)",
    title: "Catálogo Maestro de Servicios",
    summary:
      "Biblioteca reutilizable de servicios (transporte, entradas, alimentación, guiado, alojamiento) para asignar como Incluidos o No incluidos en Tours y Reservas.",
    steps: [
      "Busca servicios existentes o filtra entre activos y archivados.",
      "Haz clic en 'Nuevo servicio' para registrar un ítem traducido en todos los idiomas de la agencia.",
      "Haz clic en cualquier servicio para editar sus textos multi-idioma o archivarlo si ya no se utiliza.",
    ],
    rules: [
      "Cuando creas un servicio rápido desde la pestaña 'Servicios' de un Tour, también queda guardado automáticamente en este catálogo maestro.",
      "Editar un servicio aquí actualiza el catálogo hacia adelante, pero no altera las reservas que ya tomaron su snapshot.",
    ],
  },
  "services.form": {
    module: "Servicios (Catálogo)",
    title: "Ficha de Servicio del Catálogo",
    summary:
      "Configuración del nombre y descripción multi-idioma de un servicio turístico reutilizable.",
    steps: [
      "Escribe un nombre claro y conciso (ej. 'Traslado aeropuerto - hotel en servicio privado').",
      "Completa las traducciones en los demás idiomas para que al cotizar en inglés u otro idioma el snapshot salga traducido.",
      "Usa el botón Archivar/Reactivar en la cabecera si deseas ocultarlo temporalmente de los selectores.",
    ],
  },
  "recommendations.list": {
    module: "Recomendaciones (Catálogo)",
    title: "Catálogo Maestro de Recomendaciones",
    summary:
      "Biblioteca reutilizable de consejos, implementos sugeridos y advertencias para el viajero (ej. 'Llevar pasaporte original vigente', 'Ropa abrigadora e impermeable').",
    steps: [
      "Consulta y busca todas las recomendaciones registradas en el sistema.",
      "Crea nuevas recomendaciones con sus traducciones para reutilizarlas en múltiples tours y reservas.",
    ],
    rules: [
      "Al agregar un tour a una reserva, sus recomendaciones asociadas se congelan en el idioma de la reserva.",
    ],
  },
  "recommendations.form": {
    module: "Recomendaciones (Catálogo)",
    title: "Ficha de Recomendación",
    summary:
      "Edición multi-idioma de una recomendación o indicación previa al viaje.",
    steps: [
      "Redacta la recomendación en el idioma base y completa sus traducciones en las pestañas de idioma.",
      "Guarda los cambios para que esté disponible tanto en Tours como en el buscador de Reservas.",
    ],
  },
  "variant-attributes.list": {
    module: "Atributos de Variante",
    title: "Ejes de Variación para Tarifarios",
    summary:
      "Dimensiones que hacen variar el precio de un tour (ej. 'Categoría de Hotel', 'Tipo de Tren', 'Modalidad de Servicio: Privado vs Grupal').",
    steps: [
      "Crea un eje por cada criterio comercial que cambie la tarifa de tus tours.",
      "Haz clic en un eje existente para configurar su lista de Valores posibles (ej. dentro de 'Categoría de Hotel': 3 Estrellas, 4 Estrellas, 5 Estrellas).",
    ],
    rules: [
      "Estos ejes se utilizan en el Paso 2 del Tarifario de cada Tour para generar automáticamente las combinaciones de venta (variantes).",
    ],
  },
  "variant-attributes.new": {
    module: "Atributos de Variante",
    title: "Nuevo Eje de Variación",
    summary:
      "Creación de una nueva dimensión de variación comercial para los tours.",
    steps: [
      "Define un código único y el nombre del eje en los idiomas activos.",
      "Una vez creado el eje, podrás agregarle sus valores específicos en la pantalla de edición.",
    ],
  },
  "variant-attributes.detail": {
    module: "Atributos de Variante",
    title: "Editar Eje de Variación y sus Valores",
    summary:
      "Configuración de los datos del eje y administración de la tabla de opciones (Valores) que los tours pueden habilitar.",
    steps: [
      "En la parte superior, edita el nombre multi-idioma del eje de variación.",
      "En la sección inferior ('Valores'), haz clic en 'Nuevo valor' para añadir cada opción disponible (ej. 'Tren Expedition', 'Tren Vistadome').",
      "Ordena o archiva valores individuales según la oferta comercial vigente.",
    ],
  },
  "variant-attributes.value.form": {
    module: "Atributos de Variante · Valores",
    title: "Ficha de Valor de Eje de Variación",
    summary:
      "Definición de una opción concreta dentro del eje de variación seleccionado.",
    steps: [
      "Ingresa el código, el orden de visualización y el nombre traducido del valor.",
      "Guarda para volver a la ficha del eje y verlo disponible en el Tarifario de Tours.",
    ],
  },
});
