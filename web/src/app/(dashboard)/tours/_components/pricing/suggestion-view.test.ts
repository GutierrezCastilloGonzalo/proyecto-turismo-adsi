import { describe, expect, it } from "vitest";

import {
  formatQuotedRate,
  groupLinesByDay,
  usedRates,
} from "./suggestion-view";

describe("formatQuotedRate", () => {
  it("pone el 1 en la moneda más fuerte", () => {
    expect(formatQuotedRate({ rate: 3.72, base: "USD", target: "PEN" })).toBe(
      "1 USD = 3.72 PEN",
    );
    // Guardada al revés (1 PEN = 0.25 USD): se muestra desde USD.
    expect(formatQuotedRate({ rate: 0.25, base: "PEN", target: "USD" })).toBe(
      "1 USD = 4.00 PEN",
    );
  });

  it("conserva hasta 4 decimales sin ceros de sobra", () => {
    expect(
      formatQuotedRate({ rate: 31.3212, base: "PEN", target: "RSD" }),
    ).toBe("1 PEN = 31.3212 RSD");
    expect(formatQuotedRate({ rate: 3.7, base: "USD", target: "PEN" })).toBe(
      "1 USD = 3.70 PEN",
    );
  });
});

const line = (over: Record<string, unknown>) => ({
  itineraryCostId: Math.random().toString(),
  dayNumber: 1,
  convertedAmount: 10,
  quotedRate: null,
  quotedBaseCurrencyCode: null,
  quotedTargetCurrencyCode: null,
  rateDate: null,
  isProratedAtSale: false,
  ...over,
});

describe("groupLinesByDay", () => {
  it("agrupa por día en orden y separa lo por pasajero de lo que se divide al vender", () => {
    const groups = groupLinesByDay([
      line({ dayNumber: 2, convertedAmount: 5 }),
      line({ dayNumber: 1, convertedAmount: 10 }),
      line({ dayNumber: 1, convertedAmount: 2.5 }),
      line({ dayNumber: 1, convertedAmount: 180, isProratedAtSale: true }),
    ]);
    expect(
      groups.map((g) => [g.day, g.lines.length, g.perPax, g.prorated]),
    ).toEqual([
      [1, 3, 12.5, 180],
      [2, 1, 5, null],
    ]);
  });

  it("sin total si a alguna línea de ese tipo le falta la tasa", () => {
    const [g] = groupLinesByDay([
      line({ convertedAmount: 10 }),
      line({ convertedAmount: null }),
      line({ convertedAmount: 50, isProratedAtSale: true }),
    ]);
    expect(g.perPax).toBeNull();
    expect(g.prorated).toBe(50);
  });
});

describe("usedRates", () => {
  it("lista cada tasa usada una sola vez, con su fecha", () => {
    const rate = {
      quotedRate: 3.72,
      quotedBaseCurrencyCode: "USD",
      quotedTargetCurrencyCode: "PEN",
      rateDate: "2026-11-16",
    };
    expect(usedRates([line(rate), line(rate), line({})])).toEqual([
      { label: "1 USD = 3.72 PEN", date: "16/11/2026" },
    ]);
  });
});
