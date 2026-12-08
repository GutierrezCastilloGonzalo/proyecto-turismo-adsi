/**
 * Regla fuerte-primero para mostrar tasas: siempre `1 {fuerte} = X {débil}`.
 * Si la tasa es < 1 se invierte el fraseo (1/tasa); los datos guardados no cambian.
 */
export function strongFirstRate(
  fromCode: string,
  toCode: string,
  rate: number,
): { baseCode: string; targetCode: string; rate: number } {
  if (!Number.isFinite(rate) || rate <= 0) {
    return { baseCode: fromCode, targetCode: toCode, rate };
  }
  if (rate >= 1) return { baseCode: fromCode, targetCode: toCode, rate };
  return { baseCode: toCode, targetCode: fromCode, rate: 1 / rate };
}

export function formatRateLine(
  fromCode: string,
  toCode: string,
  rate: number,
  digits = 4,
): string {
  const s = strongFirstRate(fromCode, toCode, rate);
  if (!Number.isFinite(s.rate) || s.rate <= 0) return "";
  return `1 ${s.baseCode} = ${s.rate.toFixed(digits)} ${s.targetCode}`;
}
