import { defineGuides, defineTabsHelp } from "../define";

export const DASHBOARD_TABS_HELP = defineTabsHelp({
  sales: {
    summary:
      "Métricas comerciales en tiempo real: ingresos confirmados, ticket promedio, embudo de conversión y ranking por tour y vendedor.",
    steps: [
      "Ajusta el rango de fechas y la moneda de visualización en la barra superior de filtros.",
      "Analiza la evolución de ventas, el estado de las cotizaciones y el desempeño del equipo comercial.",
    ],
  },
  collections: {
    summary:
      "Indicadores financieros de recaudación, saldos por cobrar y flujo de pagos verificados.",
    steps: [
      "Consulta el estado de las cuentas por cobrar y dirígete al módulo Cobranzas para aprobar abonos pendientes.",
    ],
  },
  operations: {
    summary:
      "Panorama operativo de próximas salidas de tours, volumen de pasajeros y seguimiento logístico.",
    steps: [
      "Supervisa la carga operativa del periodo seleccionado y revisa incidencias en el módulo de Incidencias.",
    ],
  },
});

export const dashboardGuides = defineGuides({
  launcher: {
    module: "Inicio",
    title: "Lanzador de aplicaciones",
    summary:
      "Punto de partida de Tourism Hub: reúne todos los módulos a los que tienes acceso.",
    steps: [
      "Haz clic en una aplicación para abrirla (Reservas, Tours, Clientes, Cobranzas, etc.).",
      "Arrastra los íconos para ordenarlos a tu gusto; el orden se guarda en este navegador.",
      "Dentro de cada módulo, usa este mismo botón «Guía» para ver cómo funciona esa pantalla.",
    ],
    rules: [
      "Solo ves las aplicaciones permitidas por tu rol. Si falta alguna, pídele acceso a un administrador.",
    ],
  },
  dashboard: {
    module: "Dashboard",
    title: "Dashboard Comercial y Operativo",
    summary:
      "Tablero ejecutivo para monitorear el rendimiento de ventas, cobranzas y operaciones de la agencia en un periodo determinado.",
    steps: [
      "Usa los filtros superiores para elegir el rango de fechas, moneda o vendedor que deseas analizar.",
      "Alterna entre las pestañas Ventas, Cobranzas y Operaciones para cambiar el enfoque de los indicadores.",
      "Pasa el cursor sobre los gráficos para ver el desglose detallado por periodo o categoría.",
    ],
    rules: [
      "Los montos se consolidan en la moneda seleccionada utilizando los tipos de cambio registrados.",
    ],
  },
});
