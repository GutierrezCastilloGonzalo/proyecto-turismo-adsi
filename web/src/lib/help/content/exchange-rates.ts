import { defineGuides, defineTabsHelp } from "../define";

export const EXCHANGE_RATES_TABS_HELP = defineTabsHelp({
  rates: {
    summary:
      "Tasas de conversión entre monedas para cotizaciones, cobros en distinta divisa y reportes multimoneda.",
    steps: [
      "Consulta el tipo de cambio vigente entre cada par de monedas (ej. USD a PEN).",
      "Registra nuevas tasas de cambio indicando moneda origen, moneda destino, valor y vigencia.",
    ],
  },
  currencies: {
    summary:
      "Catálogo de divisas habilitadas en el ERP (código ISO, símbolo y decimales).",
    steps: [
      "Verifica qué monedas están activas para usarlas en Tarifarios de Tours, Reservas y Cobranzas.",
    ],
  },
});

export const exchangeRatesGuides = defineGuides({
  "exchange-rates.list": {
    module: "Tipos de Cambio y Monedas",
    title: "Tipos de Cambio",
    summary:
      "Control de tasas de conversión entre divisas para cotizaciones, cobros multimoneda y reportes.",
    steps: [
      "Alterna entre 'Tipos de Cambio' y 'Monedas' en las pestañas superiores.",
      "Registra la tasa de conversión vigente entre dos monedas habilitadas.",
    ],
    rules: [
      "Al registrar o convertir montos en reservas y cobranzas, el sistema utiliza el tipo de cambio vigente configurado aquí.",
    ],
  },
  "exchange-rates.form": {
    module: "Tipos de Cambio y Monedas",
    title: "Ficha de Tipo de Cambio",
    summary:
      "Definición de moneda base, moneda destino, tasa de conversión y fecha de vigencia.",
    steps: [
      "Selecciona las divisas de origen y destino, ingresa el factor de cambio con precisión decimal y guarda.",
    ],
  },
  "currencies.list": {
    module: "Tipos de Cambio · Monedas",
    title: "Catálogo de Monedas",
    summary:
      "Divisas habilitadas en la plataforma para tarifarios de tours, reservas y pagos (ej. USD, PEN, EUR).",
    steps: [
      "Revisa las monedas activas o registra una nueva indicando su código ISO de 3 letras y símbolo.",
    ],
  },
  "currencies.form": {
    module: "Tipos de Cambio · Monedas",
    title: "Ficha de Moneda",
    summary: "Configuración de código ISO, nombre y símbolo monetario.",
    steps: [
      "Completa los datos estándar de la divisa y asegúrate de que esté activa para usarla en precios y reservas.",
    ],
  },
});
