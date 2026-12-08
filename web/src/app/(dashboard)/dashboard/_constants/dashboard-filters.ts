import type {
  ComparisonKey,
  PresetKey,
  RateSourceKey,
} from "../_types/dashboard-filters";

export const PRESET_OPTIONS: { value: PresetKey; label: string }[] = [
  { value: "thisMonth", label: "Este mes" },
  { value: "lastMonth", label: "Mes anterior" },
  { value: "last7", label: "Últimos 7 días" },
  { value: "today", label: "Hoy" },
  { value: "yesterday", label: "Ayer" },
  { value: "thisYear", label: "Este año" },
  { value: "custom", label: "Personalizado" },
];

export const SALE_CURRENCIES = [
  { value: "all", label: "Moneda: Todas" },
  { value: "PEN", label: "Moneda: PEN" },
  { value: "USD", label: "Moneda: USD" },
  { value: "EUR", label: "Moneda: EUR" },
];

export const DISPLAY_CURRENCIES = [
  { value: "original", label: "Ver: Original" },
  { value: "PEN", label: "Ver: PEN" },
  { value: "USD", label: "Ver: USD" },
  { value: "EUR", label: "Ver: EUR" },
];

export const RATE_SOURCES: { value: RateSourceKey; label: string }[] = [
  { value: "historical", label: "Tasa histórica (día de venta)" },
  { value: "current", label: "Tasa actual" },
  { value: "manual", label: "Tasa manual" },
];

export const COMPARISON_OPTIONS: { value: ComparisonKey; label: string }[] = [
  { value: "previous", label: "Vs. Periodo anterior" },
  { value: "lastYear", label: "Vs. Año pasado" },
  { value: "none", label: "Sin comparación" },
];
