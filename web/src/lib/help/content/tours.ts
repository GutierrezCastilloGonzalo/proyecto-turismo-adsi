import { defineGuides, defineTabsHelp } from "../define";

export const TOUR_LABELS_TABS_HELP = defineTabsHelp({
  categories: {
    summary:
      "Clasificación principal por tipo de experiencia (ej. Aventura, Cultural, Gastronómico, Vivencial).",
    steps: [
      "Crea categorías con su nombre traducido en los idiomas activos y asígnales un color identificador.",
      "Archiva categorías en desuso sin afectar los tours que ya las tenían asignadas.",
    ],
  },
  destinations: {
    summary:
      "Ubicaciones geográficas, ciudades o regiones donde operan los tours (ej. Cusco, Valle Sagrado, Arequipa, Puno).",
    steps: [
      "Registra cada destino con su código, ubicación y traducciones.",
      "Un mismo tour puede vincularse a múltiples destinos si forma parte de un circuito.",
    ],
  },
  tags: {
    summary:
      "Etiquetas transversales y atributos rápidos para búsqueda comercial (ej. Ideal familias, Full Day, Alta montaña, Pet friendly).",
    steps: [
      "Crea etiquetas cortas multi-idioma y elige su color visual.",
      "Úsalas en la ficha del tour para destacar características rápidas en el catálogo.",
    ],
  },
});

export const TOURS_APP_TABS_HELP = defineTabsHelp({
  tours: {
    summary:
      "Catálogo principal de paquetes y experiencias turísticas comercializables.",
    steps: [
      "Filtra tours por estado (Activo, Borrador, Archivado), categoría o destino.",
      "Crea un nuevo tour, duplica uno existente como plantilla o entra a su ficha para configurar itinerario y precios.",
    ],
  },
  labels: {
    summary:
      "Taxonomía para clasificar y organizar los tours del catálogo (Categorías, Destinos y Palabras clave).",
    steps: [
      "Alterna entre las sub-pestañas Categorías, Destinos y Palabras clave.",
      "Crea y traduce las etiquetas para que estén disponibles al editar la ficha de cualquier tour.",
    ],
  },
});

export const TOUR_DETAIL_TABS_HELP = defineTabsHelp({
  details: {
    summary:
      "Ficha general del tour: nombre comercial e información descriptiva en varios idiomas, duración, dificultad y clasificación.",
    steps: [
      "Completa el nombre y resumen en el idioma principal y usa las pestañas de idioma para añadir traducciones.",
      "Define la duración exacta en días y noches, el nivel de dificultad y el tipo de tour.",
      "Asocia la categoría principal, los destinos visitados y las palabras clave para facilitar su búsqueda comercial.",
    ],
    tip: "Si cambias de pestaña con cambios sin guardar, el sistema te avisará para evitar que pierdas tu edición.",
  },
  itinerary: {
    summary:
      "Plantilla día por día del recorrido del tour en todos los idiomas habilitados.",
    steps: [
      "Crea un bloque por cada día previsto en la duración del tour (Día 1, Día 2, etc.).",
      "Redacta el título y el detalle de actividades de cada día usando el editor de texto enriquecido y completa sus traducciones.",
    ],
    tip: "Este itinerario sirve como plantilla maestra: cada vez que un vendedor agregue este tour a una reserva, se tomará una captura editable en el idioma del cliente.",
  },
  gallery: {
    summary:
      "Banco visual del tour con soporte de arrastrar y soltar (drag & drop) y selección de portada.",
    steps: [
      "Sube fotografías representativas del tour y añade textos alternativos descriptivos.",
      "Arrastra las tarjetas para definir el orden de aparición y marca la imagen principal como portada.",
    ],
    tip: "Mantén al menos una imagen de portada de alta calidad para identificar el tour rápidamente en el catálogo.",
  },
  services: {
    summary:
      "Plantilla maestra de servicios incluidos y no incluidos que ofrece el tour por defecto.",
    steps: [
      "En la columna izquierda ('Incluidos') y derecha ('No incluidos'), busca servicios existentes del catálogo o crea uno nuevo al vuelo.",
      "Usa las flechas para ordenar la importancia de cada servicio o el ícono (⇄) para pasarlo de Incluido a No incluido.",
    ],
    tip: "Al cotizar este tour en una reserva, ambos listados se copiarán automáticamente a la pestaña 'Servicios' de la reserva.",
  },
  recommendations: {
    summary:
      "Plantilla maestra de consejos y requisitos previos para los viajeros que contraten este tour.",
    steps: [
      "Busca recomendaciones frecuentes en la barra inferior o crea una nueva directamente (se agregará también al catálogo general).",
      "Ordena las recomendaciones con las flechas (↑/↓) o edita su nombre si necesitas corregirlo.",
    ],
    tip: "Estas recomendaciones se congelan automáticamente en la reserva cuando el tour es agregado al paquete del cliente.",
  },
  rates: {
    summary:
      "Gestión económica integral del tour dividida en 2 sub-pestañas: Costos operativos y Tarifario de venta.",
    steps: [
      "En 'Costos', registra cuánto te cuesta operar cada día del tour con tus proveedores.",
      "En 'Tarifario', configura la moneda, ejes de variación y precios de venta finales por variante y número de pasajeros.",
    ],
    tip: "Revisa la guía lateral 'Preparación para la venta' a la izquierda para verificar si falta algún requisito antes de activar el tour.",
  },
});

export const TOUR_PRICING_TABS_HELP = defineTabsHelp({
  costs: {
    summary:
      "Estructura de costos operativos del tour asociados a cada día del itinerario y proveedor.",
    steps: [
      "Selecciona el día del itinerario o visualiza todos los costos operativos del tour.",
      "Haz clic en 'Agregar costo' para vincular un proveedor, concepto, moneda, monto y unidad de cobro (Por pasajero o Por grupo).",
      "Úsalo como referencia base para calcular tus márgenes antes de definir el Tarifario de venta.",
    ],
    tip: "Para registrar costos por día, primero debes haber creado al menos un día en la pestaña 'Itinerario'.",
  },
  tariff: {
    summary:
      "Matriz oficial de precios de venta en 3 pasos: Precio base, Ejes de variación (combinaciones) y Tabla de precios por rango de pasajeros.",
    steps: [
      "Paso 1 (Moneda y precio base): Define la moneda del tarifario y el precio base por persona.",
      "Paso 2 (Criterios de precio): Elige qué ejes de variación (ej. Categoría de Hotel, Tipo de Tren) alteran el precio y activa las combinaciones válidas.",
      "Paso 3 (Tabla de precios): Asigna el precio por persona para cada variante; despliega una fila si necesitas escalas por tamaño de grupo (ej. 1 pax, 2-4 pax, 5+ pax).",
    ],
    tip: "Un tour necesita tener su tarifario configurado y al menos una variante activa para poder cotizarse en el módulo de Reservas.",
  },
});

export const toursGuides = defineGuides({
  "tours.list": {
    module: "Catálogo de Tours",
    title: "Catálogo de Tours y Paquetes",
    summary:
      "Administración del portafolio de experiencias turísticas que la agencia ofrece para cotizar en reservas.",
    steps: [
      "Usa la barra de búsqueda y filtros para localizar tours por nombre, código, categoría, destino o estado.",
      "Haz clic en 'Nuevo tour' para crear una experiencia desde cero, o usa el menú de acciones (⋯) de una fila para duplicar un tour existente.",
      "Entra a cualquier tour para completar sus 6 pestañas: Datos, Itinerario, Galería, Servicios, Recomendaciones y Precios.",
    ],
    rules: [
      "Un tour en estado 'Borrador' o 'Archivado' no aparece para la venta en nuevas reservas hasta que se active.",
      "Para activar un tour, debe contar con sus datos esenciales y tarifario configurado.",
    ],
  },
  "tours.new": {
    module: "Catálogo de Tours",
    title: "Crear Nuevo Tour",
    summary:
      "Alta inicial de un tour en el catálogo definiendo su identidad básica, duración y clasificación.",
    steps: [
      "Ingresa el código único del tour, su nombre comercial y descripción en los idiomas habilitados.",
      "Configura la cantidad de días y noches, dificultad, categoría, destinos y palabras clave.",
      "Guarda la ficha para habilitar las pestañas de Itinerario, Galería, Servicios, Recomendaciones y Precios.",
    ],
    rules: [
      "La cantidad de días que definas aquí servirá como referencia para el checklist de completitud del Itinerario.",
    ],
  },
  "tours.detail": {
    module: "Catálogo de Tours",
    title: "Ficha Maestra del Tour",
    summary:
      "Configuración integral del tour: textos multi-idioma, recorrido diario, fotos, qué incluye, recomendaciones y matriz tarifaria.",
    steps: [
      "Consulta el panel izquierdo ('Preparación para la venta') para ver en tiempo real qué pestañas están completas y qué datos faltan.",
      "Recorre las pestañas superiores para cargar el Itinerario por día, Galería de fotos, Servicios (incluidos/no incluidos) y Recomendaciones.",
      "En la pestaña 'Precios', registra los Costos operativos y el Tarifario por variante.",
    ],
    rules: [
      "Todo lo que configures en Itinerario, Servicios y Recomendaciones actúa como plantilla: al vender este tour en una reserva, se creará una copia independiente (snapshot) para ese cliente.",
    ],
  },
  "tours.labels.categories.list": {
    module: "Catálogo · Etiquetas",
    title: "Categorías de Tours",
    summary:
      "Clasificación principal de los tours según el estilo de viaje (ej. Aventura, Cultural, Naturaleza).",
    steps: [
      "Alterna entre Categorías, Destinos y Palabras clave usando las sub-pestañas superiores.",
      "Crea nuevas categorías con traducciones en todos los idiomas del catálogo y un color distintivo.",
    ],
  },
  "tours.labels.categories.form": {
    module: "Catálogo · Etiquetas",
    title: "Ficha de Categoría de Tour",
    summary:
      "Configuración del nombre multi-idioma, descripción, código y color visual de una categoría de tour.",
    steps: [
      "Completa el nombre en el idioma principal y revisa las pestañas de traducción.",
      "Elige un color para identificar rápidamente los tours de esta categoría en las tablas.",
    ],
  },
  "tours.labels.destinations.list": {
    module: "Catálogo · Etiquetas",
    title: "Destinos Turísticos",
    summary:
      "Catálogo de ciudades, regiones o atractivos geográficos vinculados a los tours.",
    steps: [
      "Registra los destinos donde opera la agencia para poder asignarlos en la ficha de cada tour.",
      "Filtra o edita destinos existentes manteniendo sus nombres traducidos.",
    ],
  },
  "tours.labels.destinations.form": {
    module: "Catálogo · Etiquetas",
    title: "Ficha de Destino Turístico",
    summary:
      "Definición de nombre, país/región y traducciones de un destino geográfico.",
    steps: [
      "Ingresa los datos del destino y guarda los cambios para que esté disponible en el selector de tours.",
    ],
  },
  "tours.labels.tags.list": {
    module: "Catálogo · Etiquetas",
    title: "Palabras Clave (Tags) de Tours",
    summary:
      "Etiquetas rápidas para destacar atributos comerciales o públicos objetivo en los tours.",
    steps: [
      "Crea etiquetas breves (ej. 'Full Day', 'Familiar', 'Trekking') con su color y traducción.",
      "Asígnalas libremente a uno o varios tours desde la pestaña Datos del tour.",
    ],
  },
  "tours.labels.tags.form": {
    module: "Catálogo · Etiquetas",
    title: "Ficha de Palabra Clave",
    summary: "Creación o edición de una etiqueta transversal para tours.",
    steps: [
      "Define el texto en cada idioma habilitado, selecciona su color y guarda.",
    ],
  },
});
