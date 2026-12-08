import { defineGuides, defineTabsHelp } from "../define";

export const BILLING_TABS_HELP = defineTabsHelp({
  inbox: {
    summary:
      "Bandeja de control financiero con todos los abonos y comprobantes registrados por los vendedores que esperan validación.",
    steps: [
      "Revisa el monto declarado, método de pago, fecha y abre el comprobante adjunto.",
      "Aprueba el pago para descontarlo en firme del saldo de la reserva, o recházalo dejando una observación para el vendedor.",
    ],
    tip: "El contador junto al título de la pestaña te indica cuántos pagos están esperando revisión en este momento.",
  },
  receivables: {
    summary:
      "Listado consolidado de todas las reservas confirmadas que aún mantienen saldo pendiente de pago.",
    steps: [
      "Identifica rápidamente cuánto se ha cobrado, cuánto falta por cobrar y cuándo viaja cada cliente.",
      "Haz clic en cualquier reserva para abrir directamente su pestaña de Cobranzas y registrar un nuevo abono.",
    ],
    tip: "Prioriza las reservas cuya fecha de viaje esté próxima y aún presenten saldo en ámbar.",
  },
});

export const billingGuides = defineGuides({
  billing: {
    module: "Cuentas por Cobrar",
    title: "Cuentas por Cobrar y Verificación de Abonos",
    summary:
      "Supervisión financiera centralizada: verifica los abonos reportados por ventas y controla qué reservas tienen saldo pendiente sin tener que abrirlas una por una.",
    steps: [
      "En la pestaña 'Por verificar', revisa los pagos recién registrados, inspecciona sus comprobantes y apruébalos o recházalos.",
      "En la pestaña 'Cuentas por cobrar', filtra y monitorea todas las reservas confirmadas que aún deben saldo.",
      "Haz clic en el enlace de cualquier reserva para ir directo a su cuenta corriente detallada.",
    ],
    rules: [
      "Solo los pagos verificados/aprobados consolidan el saldo en firme.",
    ],
  },
});
