import { describe, expect, it } from "vitest";

import {
  describeBatch,
  describeBatchRun,
  describePairResult,
  describeRateSyncPreview,
  previewRateLabel,
} from "./rate-sync-summary";

const preview = (created: number, updated: number, unchanged: number) => ({
  fromDate: "2026-11-18",
  toDate: "2026-11-18",
  created,
  updated,
  unchanged,
  fingerprint: "x",
});

describe("describeRateSyncPreview", () => {
  it("cuenta lo que se crea y actualiza, con el par y la fecha", () => {
    expect(describeRateSyncPreview(preview(1, 0, 0), "PEN", "RSD")).toEqual({
      canApply: true,
      text: "Se creará 1 tipo de cambio PEN → RSD del 18/11/2026.",
    });
    expect(describeRateSyncPreview(preview(0, 2, 0), "PEN", "RSD").text).toBe(
      "Se actualizarán 2 tipos de cambio PEN → RSD del 18/11/2026.",
    );
  });

  it("si ya está al día no hay nada que aplicar", () => {
    expect(describeRateSyncPreview(preview(0, 0, 1), "PEN", "RSD")).toEqual({
      canApply: false,
      text: "El tipo de cambio PEN → RSD del 18/11/2026 ya está al día.",
    });
  });
});

describe("describeBatch", () => {
  it("cuenta cuántos pares se guardarán y cuántos fallaron", () => {
    expect(
      describeBatch([
        { status: "ready" },
        { status: "ready" },
        { status: "upToDate" },
        { status: "failed" },
      ]),
    ).toBe(
      "Se guardarán 2 de 4 pares. 1 ya está al día. 1 no se pudo traer: cárgalo a mano.",
    );
  });

  it("singular y sin partes vacías", () => {
    expect(describeBatch([{ status: "ready" }])).toBe(
      "Se guardará 1 de 1 par.",
    );
    expect(describeBatch([{ status: "failed" }, { status: "failed" }])).toBe(
      "Se guardarán 0 de 2 pares. 2 no se pudieron traer: cárgalos a mano.",
    );
  });
});

describe("describePairResult", () => {
  it("resume un par en una línea: qué cambia y con qué fecha", () => {
    expect(describePairResult(preview(1, 0, 0))).toBe("1 nuevo · 18/11/2026");
    expect(describePairResult(preview(0, 2, 0))).toBe(
      "2 actualizados · 18/11/2026",
    );
    expect(describePairResult(preview(1, 1, 0))).toBe(
      "1 nuevo · 1 actualizado · 18/11/2026",
    );
    expect(describePairResult(preview(0, 0, 1))).toBe("Al día · 18/11/2026");
  });
});

describe("describeBatchRun", () => {
  it("dice cuántos pares quedaron sincronizados", () => {
    expect(describeBatchRun(9, 0)).toBe("Se sincronizaron 9 pares.");
    expect(describeBatchRun(1, 0)).toBe("Se sincronizó 1 par.");
  });

  it("si alguno falló, lo dice y manda a cargarlo a mano", () => {
    expect(describeBatchRun(7, 2)).toBe(
      "Se sincronizaron 7 de 9 pares. 2 no se pudieron: cárgalos a mano.",
    );
    expect(describeBatchRun(0, 1)).toBe(
      "No se sincronizó ningún par. 1 no se pudo: cárgalo a mano.",
    );
  });
});

describe("previewRateLabel", () => {
  it("muestra la tasa con la cotización más reciente, como la lista de usadas", () => {
    expect(
      previewRateLabel(
        {
          quotes: [
            { rateDate: "2026-11-17", buyRate: 3.7, sellRate: 3.71 },
            { rateDate: "2026-11-18", buyRate: 3.74, sellRate: 3.745 },
          ],
        },
        "USD",
        "PEN",
      ),
    ).toEqual({ label: "1 USD = 3.745 PEN", date: "18/11/2026" });
  });

  it("invierte cuando la tasa es menor a 1, igual que la lista de usadas", () => {
    expect(
      previewRateLabel(
        {
          quotes: [
            { rateDate: "2026-11-18", buyRate: 0.0003, sellRate: 0.00034 },
          ],
        },
        "CLP",
        "PEN",
      ),
    ).toEqual({ label: "1 PEN = 2941.1765 CLP", date: "18/11/2026" });
  });

  it("sin cotizaciones no inventa nada", () => {
    expect(previewRateLabel({ quotes: null }, "USD", "PEN")).toBeNull();
    expect(previewRateLabel({}, "USD", "PEN")).toBeNull();
  });
});
