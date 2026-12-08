import { defineGuides, defineTabsHelp } from "../define";

export const CORRESPONDENCE_TABS_HELP = defineTabsHelp({
  Primary: {
    summary:
      "Conversaciones directas con clientes, consultas de cotizaciones y seguimiento de reservas.",
  },
  Social: {
    summary:
      "Mensajes y notificaciones provenientes de redes sociales y portales.",
  },
  Promotions: {
    summary: "Campañas, boletines y correos comerciales o de marketing.",
  },
  Updates: {
    summary:
      "Alertas automáticas, confirmaciones de sistemas externos y avisos operativos.",
  },
  Forums: {
    summary: "Mensajes de listas de correo y grupos de discusión.",
  },
});

export const communicationsGuides = defineGuides({
  incidents: {
    module: "Incidencias",
    title: "Registro y Control de Incidencias Operativas",
    summary:
      "Seguimiento de imprevistos ocurridos durante la operación de las reservas (retrasos, cambios de proveedor, emergencias) y el sobrecosto real asumido.",
    steps: [
      "Filtra incidencias por severidad, estado (Abierta, En proceso, Resuelta) o reserva afectada.",
      "Haz clic en 'Registrar incidencia' para documentar un imprevisto vinculándolo a la reserva correspondiente.",
      "Al solucionar el problema, registra la resolución final y el costo adicional real si la agencia tuvo que asumir un gasto extra.",
    ],
    rules: [
      "Registrar el sobrecosto real permite medir el impacto financiero de los imprevistos operativos sobre el margen de las ventas.",
    ],
  },
  correspondence: {
    module: "Correspondencia",
    title: "Buzón Integrado de Correos",
    summary:
      "Cliente de correo conectado a tu cuenta para comunicarte con clientes y dar seguimiento a reservas sin salir del ERP.",
    steps: [
      "Usa el panel izquierdo para cambiar de carpeta (Recibidos, Enviados, Destacados) o redactar un 'Nuevo correo'.",
      "Filtra tus hilos por categoría (Principal, Social, Promociones, Actualizaciones) con las pestañas superiores.",
      "Selecciona una conversación para leer el historial completo y responder directamente al cliente.",
    ],
    rules: [
      "Si aún no has conectado tu cuenta de correo, configúrala primero desde 'Mi Cuenta → Servidor de correos'.",
    ],
  },
  "email-deliveries": {
    module: "Entregas de Correo",
    title: "Auditoría y Monitoreo de Correos Enviados",
    summary:
      "Registro técnico de todos los correos transaccionales y notificaciones salientes del sistema, con estado de entrega y opción de reintento.",
    steps: [
      "Filtra los envíos por estado (Entregado, En cola, Fallido) desde la barra lateral o buscador.",
      "Selecciona un envío para inspeccionar el destinatario, asunto, fecha de intento y detalle técnico del servidor.",
      "Si un correo falló por un problema temporal de red, usa el botón 'Reintentar envío'.",
    ],
  },
  notifications: {
    module: "Notificaciones",
    title: "Centro de Notificaciones y Alertas",
    summary:
      "Bandeja completa de avisos operativos, comerciales y del sistema recibidos en tiempo real.",
    steps: [
      "Alterna entre 'Todas' y 'No leídas' para enfocarte en los avisos pendientes.",
      "Haz clic en una notificación para marcarla como leída o navegar al recurso relacionado.",
    ],
  },
});
