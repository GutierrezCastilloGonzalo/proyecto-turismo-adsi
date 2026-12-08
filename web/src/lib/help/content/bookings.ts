import { defineGuides, defineTabsHelp } from "../define";

export const BOOKING_DETAIL_TABS_HELP = defineTabsHelp({
  sale: {
    summary:
      "Configura los datos comerciales de la reserva (cliente, vendedor, fecha tentativa, moneda) y las líneas del paquete.",
    steps: [
      "Revisa o actualiza el cliente titular, fecha tentativa de viaje, cantidad de pasajeros e idioma de la reserva.",
      "En 'Paquete', usa 'Agregar tour' para elegir el tour, la variante (ej. categoría de hotel/tren) y la fecha del servicio.",
      "Haz clic en el ícono de captura de cualquier línea para ver su precio congelado.",
    ],
    tip: "Al agregar un tour al paquete, el sistema clona automáticamente su Itinerario, Servicios y Recomendaciones en el idioma de la reserva. Solo puedes editar la venta mientras esté en estado Cotización (QUOTE).",
  },
  itinerary: {
    summary:
      "Recorrido día por día congelado específicamente para esta reserva en el idioma del cliente.",
    steps: [
      "Revisa los días generados automáticamente al agregar tours al paquete.",
      "Haz clic en un día para personalizar su título o descripción enriquecida solo para este cliente, o agrega un día libre adicional.",
      "Reordena o elimina días según el cronograma acordado antes de confirmar la venta.",
    ],
    tip: "Los cambios que hagas aquí son informativos para esta reserva y no alteran la plantilla original del catálogo de tours. Se bloquea al confirmar la reserva.",
  },
  services: {
    summary:
      "Listado informativo de qué incluye y qué no incluye el paquete de esta reserva, copiado del catálogo al agregar cada tour.",
    steps: [
      "Revisa las dos columnas: 'Incluidos en la reserva' y 'No incluidos'.",
      "Usa las flechas (↑/↓) para cambiar el orden, el ícono de intercambio (⇄) para mover un ítem entre Incluido y No incluido, o el lápiz para ajustar el texto.",
      "Desde el buscador inferior de cada columna puedes elegir otro servicio del catálogo o escribir uno nuevo personalizado para esta reserva.",
    ],
    tip: "Si eliminas un tour del paquete en la pestaña Venta, sus servicios clonados se limpian automáticamente, conservando los que hayas agregado manualmente al paquete.",
  },
  recommendations: {
    summary:
      "Consejos prácticos e indicaciones de viaje (qué llevar, clima, documentos, altura) congelados para los pasajeros de esta reserva.",
    steps: [
      "Verifica las recomendaciones traídas automáticamente de los tours del paquete.",
      "Edita cualquier texto con el botón del lápiz para adaptarlo al perfil del grupo, o reordena la prioridad con las flechas.",
      "Usa el buscador inferior para añadir recomendaciones existentes del catálogo o redactar una nueva indicación exclusiva para esta reserva.",
    ],
    tip: "Al igual que Itinerario y Servicios, las recomendaciones son de carácter informativo y permanecen editables únicamente mientras la reserva esté en Cotización.",
  },
  passengers: {
    summary:
      "Nómina (manifiesto) de viajeros asignados a los cupos vendidos, con control de documentos y vencimientos.",
    steps: [
      "Carga los pasajeros asignándolos a sus asientos o usa el botón para copiar los datos del cliente titular como pasajero líder.",
      "Completa nombres, documento de identidad/pasaporte, fecha de nacimiento, nacionalidad y notas médicas o alimentarias.",
      "Verifica las alertas de vencimiento de documentos respecto a la fecha de viaje.",
    ],
    tip: "Esta pestaña se desbloquea cuando la reserva pasa a Confirmada. El badge en la pestaña te indica cuántos cupos faltan completar (ej. 2/4).",
  },
  billing: {
    summary:
      "Cuenta corriente de la reserva: responsables de pago (titulares), registro de abonos, comprobantes y saldo pendiente.",
    steps: [
      "Configura uno o más titulares de pago (Holders) si la cuenta se divide entre varios pagadores.",
      "Registra cada abono recibido indicando monto, moneda, método de pago y adjunta el comprobante bancario o voucher.",
      "Supervisa el estado de verificación de cada pago (Pendiente, Aprobado, Rechazado) y el saldo restante de la reserva.",
    ],
    tip: "El badge en la pestaña muestra el saldo pendiente de cobro y desaparece automáticamente cuando la reserva queda saldada al 100%.",
  },
  purchases: {
    summary:
      "Órdenes de compra a proveedores generadas desde los costos del itinerario, con lo pagado y el saldo de cada una.",
    steps: [
      "Genera las compras desde la pestaña Itinerario: se arma una orden por proveedor y moneda con los costos que todavía no tienen orden.",
      "Haz clic en el código de una orden para abrir su detalle: editar líneas, enviarla, confirmarla con el código del proveedor o anularla.",
      "Registra los pagos al proveedor desde el detalle de la orden y adjunta el voucher; el saldo y el estado de pago se actualizan solos.",
    ],
    tip: "Solo se generan compras de una reserva Confirmada. Las deudas con proveedores de todas las reservas se ven en Cuentas por pagar.",
  },
});

export const bookingsGuides = defineGuides({
  "bookings.list": {
    module: "Reservas",
    title: "Listado General de Reservas y Cotizaciones",
    summary:
      "Control central de todas las cotizaciones en curso, ventas confirmadas y reservas canceladas de la agencia.",
    steps: [
      "Filtra o busca reservas por código, nombre de reserva, cliente, estado (Cotización, Confirmada, Cancelada) o fechas.",
      "Haz clic en 'Nueva reserva' para iniciar una cotización desde cero.",
      "Haz clic sobre cualquier fila para abrir la ficha completa de la reserva y gestionar su paquete, itinerario, servicios, pasajeros y pagos.",
    ],
    rules: [
      "Toda reserva nace en estado Cotización (QUOTE) y permite libre edición antes de confirmarse.",
      "Al pasar a Confirmada (CONFIRMED), los precios, tours e itinerario quedan congelados y se habilitan Pasajeros y Cobranzas.",
    ],
  },
  "bookings.new": {
    module: "Reservas",
    title: "Crear Nueva Cotización / Reserva",
    summary:
      "Registro inicial de una oportunidad de venta o reserva para un cliente.",
    steps: [
      "Selecciona el cliente titular (o créalo previamente en Clientes) y el vendedor responsable.",
      "Define el idioma de comunicación de la reserva, la moneda principal, cantidad estimada de pasajeros y fecha tentativa de viaje.",
      "Al guardar, serás dirigido automáticamente a la ficha de la reserva para agregar los tours del paquete y personalizar su itinerario y servicios.",
    ],
    rules: [
      "El idioma que elijas aquí determinará en qué idioma se congelarán automáticamente los textos del itinerario, servicios y recomendaciones al agregar tours.",
    ],
  },
  "bookings.detail": {
    module: "Reservas",
    title: "Ficha Integral de Reserva",
    summary:
      "Espacio de trabajo completo de la reserva: desde el armado del paquete e información para el viajero hasta la nómina de pasajeros y cobranzas.",
    steps: [
      "Sigue la 'Guía de reserva' en la columna izquierda para ver qué requisitos están listos y cuáles faltan.",
      "En estado Cotización, configura la pestaña 'Venta' y personaliza 'Itinerario', 'Servicios' y 'Recomendaciones'.",
      "Cuando el cliente acepte la propuesta, presiona 'Confirmar cotización' arriba a la derecha para congelar el acuerdo y habilitar 'Pasajeros' y 'Cobranzas'.",
    ],
    rules: [
      "Mientras esté en Cotización (QUOTE), todas las pestañas comerciales e informativas son editables.",
      "Una vez Confirmada (CONFIRMED), el paquete, itinerario, servicios y recomendaciones quedan protegidos contra cambios accidentales.",
      "Si necesitas corregir el paquete de una reserva ya confirmada, un usuario autorizado puede usar la acción de revertir a cotización en la cabecera.",
    ],
  },
});
