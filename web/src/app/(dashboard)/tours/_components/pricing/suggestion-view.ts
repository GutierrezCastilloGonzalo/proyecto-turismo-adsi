/** Formato de la tabla del cálculo de precio base (lógica pura, sin React). */

type Quoted = { rate: number; base: string; target: string };

/** Hasta 4 decimales, mínimo 2, sin ceros de sobra: 3.72, 31.3212. */
function formatNumber(value: number) {
  const fixed = value.toFixed(4).replace(/0+$/, "");
  const [int, dec = ""] = fixed.split(".");
  return `${int}.${dec.padEnd(2, "0")}`;
}

/** "1 USD = 3.72 PEN": el 1 siempre va en la moneda más fuerte. */
export function formatQuotedRate({ rate, base, target }: Quoted) {
  return rate >= 1
    ? `1 ${base} = ${formatNumber(rate)} ${target}`
    : `1 ${target} = ${formatNumber(1 / rate)} ${base}`;
}

const toDisplayDate = (iso: string) => iso.split("-").reverse().join("/");

type RateLine = {
  quotedRate?: number | string | null;
  quotedBaseCurrencyCode?: string | null;
  quotedTargetCurrencyCode?: string | null;
  rateDate?: string | null;
};

function quotedOf(line: RateLine): Quoted | null {
  if (
    line.quotedRate == null ||
    !line.quotedBaseCurrencyCode ||
    !line.quotedTargetCurrencyCode
  )
    return null;
  return {
    rate: Number(line.quotedRate),
    base: line.quotedBaseCurrencyCode,
    target: line.quotedTargetCurrencyCode,
  };
}

/** Tasas distintas usadas en el cálculo, para mostrarlas una vez arriba de la tabla. */
export function usedRates(lines: readonly RateLine[]) {
  const seen = new Map<string, { label: string; date: string }>();
  for (const line of lines) {
    const quoted = quotedOf(line);
    if (!quoted) continue;
    const label = formatQuotedRate(quoted);
    const date = line.rateDate ? toDisplayDate(line.rateDate) : "";
    seen.set(`${label}|${date}`, { label, date });
  }
  return [...seen.values()];
}

type DayLine = {
  dayNumber: number | string;
  convertedAmount?: number | string | null;
  isProratedAtSale?: boolean;
};

/** Suma convertida; null si no hay líneas o a alguna le falta la tasa. */
function sumConverted(lines: readonly DayLine[]) {
  if (lines.length === 0 || lines.some((l) => l.convertedAmount == null))
    return null;
  return (
    Math.round(
      lines.reduce((sum, l) => sum + Number(l.convertedAmount), 0) * 100,
    ) / 100
  );
}

/**
 * Agrupa por día (en orden). Separa los dos totales porque no se suman igual al vender:
 * `perPax` lo paga cada pasajero; `prorated` es un monto por grupo que se divide entre los
 * pasajeros de la reserva.
 */
export function groupLinesByDay<T extends DayLine>(lines: readonly T[]) {
  const byDay = new Map<number, T[]>();
  for (const line of lines) {
    const day = Number(line.dayNumber);
    const list = byDay.get(day);
    if (list) list.push(line);
    else byDay.set(day, [line]);
  }
  return [...byDay.entries()]
    .sort(([a], [b]) => a - b)
    .map(([day, dayLines]) => ({
      day,
      lines: dayLines,
      perPax: sumConverted(dayLines.filter((l) => !l.isProratedAtSale)),
      prorated: sumConverted(dayLines.filter((l) => l.isProratedAtSale)),
    }));
}
