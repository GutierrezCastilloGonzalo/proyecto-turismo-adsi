import type { components } from "@/lib/api-types";

import { variantGeneratingLines } from "./combination-picker";

type Line = components["schemas"]["TourAttributeLineResponse"];
type Value = components["schemas"]["TourAttributeValueResponse"];
type Variant = components["schemas"]["TourVariantResponse"];
type Tier = components["schemas"]["VariantPriceTierResponse"];

/**
 * Espejo en el cliente de VariantPricingService (Pricing.Application). Si el
 * backend cambia la regla de precio, este archivo es el único que hay que tocar
 * en el admin: la tabla de precios de la ficha del tour se calcula de acá, la
 * cotización real de una reserva sigue yendo a POST /variants/quote.
 */

export function roundMoney(amount: number) {
  return Math.round(amount * 100) / 100;
}

/** Misma firma que TourVariant.BuildSignature: GUIDs "N" ordenados, unidos por "|". */
export function signatureOf(valueIds: string[]) {
  return valueIds
    .map((id) => id.replace(/-/g, "").toLowerCase())
    .sort()
    .join("|");
}

export type Combination = {
  /** Una opción por criterio, en el orden de los criterios. */
  values: Value[];
};

/** Producto cartesiano de las opciones activas de cada criterio que afecta precio. */
export function combinationsOf(lines: Line[]): Combination[] {
  const relevant = variantGeneratingLines(lines).map((line) =>
    line.values.filter((value) => value.isActive),
  );
  // Un criterio sin opciones no genera ninguna combinación: no hay nada que vender.
  if (relevant.some((values) => values.length === 0)) return [];

  return relevant.reduce<Combination[]>(
    (acc, values) =>
      acc.flatMap((combo) =>
        values.map((value) => ({ values: [...combo.values, value] })),
      ),
    [{ values: [] }],
  );
}

export type PriceRow = {
  key: string;
  signature: string;
  valueIds: string[];
  label: string;
  /** null cuando los ajustes dejan el precio en negativo (el backend lo rechaza). */
  pricePerPax: number | null;
  variant: Variant | null;
  tier: Tier | null;
  effectivePricePerPax: number | null;
  total: number | null;
};

export type PriceMatrix = {
  rows: PriceRow[];
  /** Variantes que ya no corresponden a ninguna combinación vigente. */
  orphanVariants: number;
};

export function tierFor(variant: Variant | null, pax: number): Tier | null {
  if (!variant) return null;
  return (
    variant.tiers.find(
      (tier) =>
        tier.isActive &&
        Number(tier.minPax) <= pax &&
        pax <= Number(tier.maxPax),
    ) ?? null
  );
}

export function buildPriceMatrix({
  basePrice,
  lines,
  variants,
  pax,
}: {
  basePrice: number;
  lines: Line[];
  variants: Variant[];
  pax: number;
}): PriceMatrix {
  const bySignature = new Map(
    variants
      .filter((variant) => variant.isActive)
      .map((variant) => [variant.combinationSignature, variant] as const),
  );
  const seen = new Set<string>();

  const rows = combinationsOf(lines).map<PriceRow>(({ values }) => {
    const valueIds = values.map((value) => value.id);
    const signature = signatureOf(valueIds);
    seen.add(signature);

    const raw = roundMoney(
      basePrice + values.reduce((sum, v) => sum + Number(v.priceExtra), 0),
    );
    const pricePerPax = raw < 0 ? null : raw;
    const variant = bySignature.get(signature) ?? null;
    const tier = pricePerPax === null ? null : tierFor(variant, pax);
    const effectivePricePerPax =
      tier !== null ? roundMoney(Number(tier.pricePerPax)) : pricePerPax;

    return {
      key: signature || "single",
      signature,
      valueIds,
      label: values.map((v) => v.valueName ?? v.valueCode).join(" · "),
      pricePerPax,
      variant,
      tier,
      effectivePricePerPax,
      total:
        effectivePricePerPax === null
          ? null
          : roundMoney(effectivePricePerPax * pax),
    };
  });

  const orphanVariants = [...bySignature.keys()].filter(
    (signature) => !seen.has(signature),
  ).length;

  return { rows, orphanVariants };
}

/**
 * Cuántas combinaciones con precios por grupo dejarían de aplicar si estas
 * opciones salieran del juego (al quitar una opción o al apagar un criterio).
 */
export function variantsWithTiersUsing(
  variants: Variant[],
  valueIds: string[],
) {
  const affected = new Set(valueIds);
  return variants.filter(
    (variant) =>
      variant.isActive &&
      variant.tiers.some((tier) => tier.isActive) &&
      variant.tourAttributeValueIds.some((id) => affected.has(id)),
  ).length;
}
