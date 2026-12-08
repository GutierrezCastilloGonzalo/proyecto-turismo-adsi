import {
  addYears,
  differenceInCalendarDays,
  endOfDay,
  endOfYear,
  format as fnsFormat,
  startOfDay,
  startOfYear,
  subYears,
} from "date-fns";
import { es } from "date-fns/locale/es";
import { formatInTimeZone, toDate, toZonedTime } from "date-fns-tz";

/**
 * Timezone for all date/time operations.
 * Peru does not observe DST, so this is always UTC-5.
 */
export const TIMEZONE = "America/Lima";

export const DATE_LOCALE = es;

/** How many years into the future date pickers allow */
export const CALENDAR_FUTURE_YEARS = 10;

const now = toZonedTime(new Date(), TIMEZONE);

export const CURRENT_YEAR = now.getFullYear();

/** Range for calendar dropdowns (1 year back, 10 forward) */
export const CALENDAR_START_MONTH = startOfYear(subYears(now, 1));
export const CALENDAR_END_MONTH = endOfYear(
  addYears(now, CALENDAR_FUTURE_YEARS),
);

/**
 * Parse a date string (yyyy-MM-dd) as start-of-day in the configured timezone.
 * Use for range start dates and single dates.
 */
export function parseDate(value: string | undefined | null): Date | undefined {
  if (!value) return undefined;
  // Append T00:00:00 to DateOnly strings (yyyy-MM-dd) to force local timezone
  // interpretation. Without it, new Date("yyyy-MM-dd") parses as UTC midnight
  // which shifts back one day in negative UTC offsets (e.g., America/Lima = UTC-5).
  const normalized = value.includes("T") ? value : `${value}T00:00:00`;
  return startOfDay(new Date(normalized));
}

/**
 * Parse a date string (yyyy-MM-dd) as end-of-day in the configured timezone.
 * Use for range end dates (e.g. academic year end, period end).
 */
export function parseDateEnd(
  value: string | undefined | null,
): Date | undefined {
  if (!value) return undefined;
  const normalized = value.includes("T") ? value : `${value}T23:59:59`;
  return endOfDay(new Date(normalized));
}

/**
 * Format a Date to yyyy-MM-dd string for form values / API calls.
 */
export function formatDateISO(date: Date): string {
  return fnsFormat(date, "yyyy-MM-dd");
}

/**
 * Format a Date for display (dd/MM/yyyy) using the configured locale.
 */
export function formatDateDisplay(date: Date): string {
  return fnsFormat(date, "dd/MM/yyyy", { locale: DATE_LOCALE });
}

/**
 * Formatea un string `yyyy-MM-dd` en texto largo (p. ej. "15 de enero de 2026")
 * usando la zona horaria y el locale configurados (`parseDate` + español).
 */
export function formatDateISOStringLong(ymd: string): string {
  const d = parseDate(ymd);
  if (!d) return ymd;
  return fnsFormat(d, "d 'de' MMMM 'de' yyyy", { locale: DATE_LOCALE });
}

/**
 * Formatea un string `yyyy-MM-dd` en texto corto (p. ej. "15 ene 2026")
 * usando la zona horaria y el locale configurados (`parseDate` + español).
 */
export function formatDateISOStringShort(ymd: string): string {
  const d = parseDate(ymd);
  if (!d) return ymd;
  return fnsFormat(d, "d MMM yyyy", { locale: DATE_LOCALE });
}

/** Día de estadía para recepción (p. ej. "vie 10 sep"). */
export function formatStayDay(ymd: string): string {
  const d = parseDate(ymd);
  if (!d) return ymd;
  return fnsFormat(d, "EEE d MMM", { locale: DATE_LOCALE }).replace(/\./g, "");
}

/** Noches entre DateOnly ISO (`[checkIn, checkOut)`). */
export function stayNights(checkIn: string, checkOut: string): number {
  const start = parseDate(checkIn);
  const end = parseDate(checkOut);
  if (!start || !end) return 0;
  return Math.max(0, differenceInCalendarDays(end, start));
}

export function formatNightsLabel(nights: number): string {
  return nights === 1 ? "1 noche" : `${nights} noches`;
}

/**
 * Format a YYYY-MM-DD range as a short label, e.g. "mar–abr 2025".
 */
export function formatDateRangeShort(
  startDate: string,
  endDate: string,
): string {
  const start = parseDate(startDate);
  const end = parseDate(endDate);
  if (!start || !end) return `${startDate}–${endDate}`;

  const fmt = (d: Date) =>
    fnsFormat(d, "MMM", { locale: DATE_LOCALE }).toLowerCase();
  const s = fmt(start);
  const e = fmt(end);
  const year = fnsFormat(start, "yyyy", { locale: DATE_LOCALE });
  return s === e ? `${s} ${year}` : `${s}–${e} ${year}`;
}

/**
 * Rango en una línea con día y mes abreviado (p. ej. "28 feb – 29 abr 2026").
 * Pensado para cabeceras de tablas; usa `parseDate` (America/Lima) y `DATE_LOCALE`.
 */
export function formatDateRangeDayMonthShort(
  startDate: string,
  endDate: string,
): string {
  const start = parseDate(startDate);
  const end = parseDate(endDate);
  if (!start || !end) return `${startDate} – ${endDate}`;

  const dayMonth = (d: Date) =>
    fnsFormat(d, "d MMM", { locale: DATE_LOCALE }).replace(/\./g, "");

  const ys = fnsFormat(start, "yyyy", { locale: DATE_LOCALE });
  const ye = fnsFormat(end, "yyyy", { locale: DATE_LOCALE });

  if (ys === ye) {
    return `${dayMonth(start)} – ${dayMonth(end)} ${ys}`;
  }
  return `${dayMonth(start)} ${ys} – ${dayMonth(end)} ${ye}`;
}

/**
 * Create a Date for the first day of a given month/year in the configured timezone.
 */
export function monthStart(year: number, month: number): Date {
  return startOfDay(
    new Date(`${year}-${String(month).padStart(2, "0")}-01T00:00:00`),
  );
}

// ── Timezone-aware conversions ──────────────────────────────────────

/**
 * Convert any Date to the configured timezone (America/Lima).
 * Useful for displaying timestamps (DateTimeOffset) in local time.
 */
export function toLocalTime(date: Date): Date {
  return toZonedTime(date, TIMEZONE);
}

/**
 * Get current time in the configured timezone.
 */
export function nowLocal(now = new Date()): Date {
  return toZonedTime(now, TIMEZONE);
}

/** Fecha calendario actual en Lima, independiente de la zona del navegador. */
export function todayLocalISO(now = new Date()): string {
  return formatInTimeZone(now, TIMEZONE, "yyyy-MM-dd");
}

/**
 * Normalize a date to start-of-day in the configured timezone.
 */
export function startOfDayLocal(date: Date): Date {
  return startOfDay(toZonedTime(date, TIMEZONE));
}

/**
 * Difference in calendar days using the configured timezone.
 * Positive means `left` is after `right`.
 */
export function differenceInDaysLocal(left: Date, right: Date): number {
  return differenceInCalendarDays(
    startOfDayLocal(left),
    startOfDayLocal(right),
  );
}

/**
 * Format a datetime for display in local timezone.
 * Handles all backend formats:
 * - With offset: "2026-03-01T15:30:00+00:00" → converted from UTC to Lima
 * - Without offset: "2026-03-01T10:30:00" → assumed to already be Lima time
 * @param pattern - date-fns format pattern (e.g. "dd/MM/yy HH:mm")
 */
export function formatInLocal(date: Date | string, pattern: string): string {
  const dateObj = typeof date === "string" ? parseDateTimeString(date) : date;
  return formatInTimeZone(dateObj, TIMEZONE, pattern, { locale: DATE_LOCALE });
}

/**
 * Parse a datetime string, treating offset-less strings as Lima time.
 * - "2026-03-01T15:30:00+00:00" → parsed as UTC (has offset)
 * - "2026-03-01T10:30:00" → parsed as Lima time (no offset)
 */
export function parseDateTimeString(value: string): Date {
  const hasOffset = /[+-]\d{2}:\d{2}$|Z$/i.test(value);
  if (hasOffset) return new Date(value);
  // No offset → treat as Lima time
  return toDate(value, { timeZone: TIMEZONE });
}

/**
 * Calcula la edad (años completos) a partir de un string `yyyy-MM-dd`.
 * Usa la zona horaria configurada (America/Lima) para evitar saltos de día.
 * Retorna `null` si la fecha es inválida, futura o produce edades fuera de
 * un rango razonable (0-130 años).
 */
export function computeAgeFromISO(
  birthDate: string | null | undefined,
): number | null {
  const birth = parseDate(birthDate ?? undefined);
  if (!birth) return null;
  const today = nowLocal();
  let age = today.getFullYear() - birth.getFullYear();
  const monthDiff = today.getMonth() - birth.getMonth();
  if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birth.getDate())) {
    age -= 1;
  }
  return age >= 0 && age <= 130 ? age : null;
}
