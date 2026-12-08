import { formatQuotedRate } from "./suggestion-view";

type SyncPreview = {
  fromDate: string;
  created: number | string;
  updated: number | string;
  unchanged: number | string;
};

const toDisplayDate = (iso: string) => iso.split("-").reverse().join("/");

/** Texto de la vista previa de sincronizar un par desde el tarifario. */
export function describeRateSyncPreview(
  preview: SyncPreview,
  from: string,
  to: string,
): { canApply: boolean; text: string } {
  const pair = `${from} → ${to} del ${toDisplayDate(preview.fromDate)}`;
  const created = Number(preview.created);
  const updated = Number(preview.updated);

  if (created + updated === 0) {
    return {
      canApply: false,
      text: `El tipo de cambio ${pair} ya está al día.`,
    };
  }

  const parts = [
    created > 0
      ? `Se ${created === 1 ? "creará 1 tipo" : `crearán ${created} tipos`} de cambio`
      : null,
    updated > 0
      ? `${created > 0 ? "y se" : "Se"} ${updated === 1 ? "actualizará 1 tipo" : `actualizarán ${updated} tipos`} de cambio`
      : null,
  ].filter(Boolean);

  return { canApply: true, text: `${parts.join(" ")} ${pair}.` };
}

export type BatchStatus = "ready" | "upToDate" | "failed";

/** Resumen de sincronizar varios pares a la vez. */
export function describeBatch(items: readonly { status: BatchStatus }[]) {
  const count = (s: BatchStatus) => items.filter((i) => i.status === s).length;
  const ready = count("ready");
  const upToDate = count("upToDate");
  const failed = count("failed");
  const total = items.length;

  const parts = [
    `Se ${ready === 1 ? "guardará" : "guardarán"} ${ready} de ${total} ${total === 1 ? "par" : "pares"}.`,
  ];
  if (upToDate > 0)
    parts.push(
      `${upToDate} ${upToDate === 1 ? "ya está" : "ya están"} al día.`,
    );
  if (failed > 0)
    parts.push(
      failed === 1
        ? "1 no se pudo traer: cárgalo a mano."
        : `${failed} no se pudieron traer: cárgalos a mano.`,
    );
  return parts.join(" ");
}

/** Una línea por par en la lista de «Sincronizar todos». */
export function describePairResult(preview: SyncPreview) {
  const created = Number(preview.created);
  const updated = Number(preview.updated);
  const date = toDisplayDate(preview.fromDate);
  if (created + updated === 0) return `Al día · ${date}`;

  const parts: string[] = [];
  if (created > 0)
    parts.push(`${created} ${created === 1 ? "nuevo" : "nuevos"}`);
  if (updated > 0)
    parts.push(`${updated} ${updated === 1 ? "actualizado" : "actualizados"}`);
  return `${parts.join(" · ")} · ${date}`;
}

/** Resumen después de aplicar los pares listos. */
export function describeBatchRun(saved: number, failed: number) {
  if (failed === 0)
    return saved === 1
      ? "Se sincronizó 1 par."
      : `Se sincronizaron ${saved} pares.`;

  const pending =
    failed === 1
      ? "1 no se pudo: cárgalo a mano."
      : `${failed} no se pudieron: cárgalos a mano.`;
  if (saved === 0) return `No se sincronizó ningún par. ${pending}`;
  return `Se sincronizaron ${saved} de ${saved + failed} pares. ${pending}`;
}

type Quote = {
  rateDate: string;
  buyRate: number | string;
  sellRate: number | string;
};

/**
 * Tasa que el preview va a guardar, en el mismo formato que la lista de «Tipos de cambio
 * usados» (el 1 va en la moneda más fuerte). Con varias cotizaciones usa la más reciente.
 */
export function previewRateLabel(
  preview: { quotes?: Quote[] | null },
  from: string,
  to: string,
) {
  const quotes = preview.quotes ?? [];
  if (quotes.length === 0) return null;
  const latest = quotes.reduce((a, b) => (a.rateDate >= b.rateDate ? a : b));
  // La conversión directa usa el tipo de venta; es el que se guarda y el que se aplicará.
  const rate = Number(latest.sellRate);
  if (!Number.isFinite(rate) || rate <= 0) return null;
  return {
    label: formatQuotedRate({ rate, base: from, target: to }),
    date: toDisplayDate(latest.rateDate),
  };
}
