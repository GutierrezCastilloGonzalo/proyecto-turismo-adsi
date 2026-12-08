"use client";

import { Loader2Icon, RefreshCwIcon } from "lucide-react";
import Link from "next/link";
import { useEffect, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";

import type { components } from "@/lib/api-types";
import { useTourTariffRateSyncBatch } from "../../_hooks/use-tour-tariff";
import type { RateSyncPair } from "./rate-sync-dialog";
import {
  describeBatch,
  describeBatchRun,
  describePairResult,
  previewRateLabel,
} from "./rate-sync-summary";

type Preview = components["schemas"]["ExchangeRateSyncPreviewResponse"];

type RowStatus =
  | "previewing"
  | "ready"
  | "upToDate"
  | "failed"
  | "saving"
  | "saved"
  | "saveFailed";

type Row = {
  pair: RateSyncPair;
  status: RowStatus;
  preview?: Preview;
  message?: string;
};

type Props = {
  tourId: string;
  /** Pares a sincronizar; `null` cierra el diálogo. */
  pairs: RateSyncPair[] | null;
  onOpenChange: (open: boolean) => void;
  onSynced: () => void;
};

const CONCURRENCY = 3;

/**
 * «Sincronizar todos»: consulta la tasa de hoy de cada par que el tour necesita (en tandas,
 * para no saturar las fuentes), muestra qué va a guardar y recién entonces guarda, un par
 * por vez para poder decir cuáles fallaron.
 */
export function RateSyncAllDialog({
  tourId,
  pairs,
  onOpenChange,
  onSynced,
}: Props) {
  const { previewAsync, applyAsync, errorMessage } =
    useTourTariffRateSyncBatch(tourId);
  const [rows, setRows] = useState<Row[]>([]);
  const [phase, setPhase] = useState<"preview" | "applying" | "done">(
    "preview",
  );
  const [result, setResult] = useState<{ saved: number; failed: number }>({
    saved: 0,
    failed: 0,
  });

  // Los pares llegan como arreglo nuevo en cada render: la clave evita reconsultar de más.
  const pairKey = pairs?.map((p) => `${p.from}|${p.to}`).join(",") ?? "";

  useEffect(() => {
    if (!pairs || pairs.length === 0) return;
    let cancelled = false;
    setRows(pairs.map((pair) => ({ pair, status: "previewing" })));
    setPhase("preview");

    const queue = [...pairs];
    const update = (pair: RateSyncPair, patch: Partial<Row>) => {
      if (cancelled) return;
      setRows((prev) =>
        prev.map((row) => (row.pair === pair ? { ...row, ...patch } : row)),
      );
    };

    const worker = async () => {
      for (let pair = queue.shift(); pair; pair = queue.shift()) {
        try {
          const preview = (await previewAsync(pair.from, pair.to)) as Preview;
          const upToDate =
            Number(preview.created) + Number(preview.updated) === 0;
          update(pair, { preview, status: upToDate ? "upToDate" : "ready" });
        } catch (error) {
          update(pair, {
            status: "failed",
            message: errorMessage(
              error,
              "No se pudo consultar el tipo de cambio.",
            ),
          });
        }
      }
    };

    void Promise.all(
      Array.from({ length: Math.min(CONCURRENCY, pairs.length) }, worker),
    );

    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pairKey]);

  const isPreviewing = rows.some((row) => row.status === "previewing");
  const readyRows = rows.filter((row) => row.status === "ready");

  const previewSummary =
    phase === "preview" && !isPreviewing
      ? describeBatch(
          rows.map((row) => ({
            status:
              row.status === "upToDate"
                ? "upToDate"
                : row.status === "failed"
                  ? "failed"
                  : "ready",
          })),
        )
      : null;

  async function confirm() {
    setPhase("applying");
    const previewFailed = rows.filter((row) => row.status === "failed").length;
    let saved = 0;
    let failed = 0;

    for (const row of readyRows) {
      setRows((prev) =>
        prev.map((r) => (r.pair === row.pair ? { ...r, status: "saving" } : r)),
      );
      try {
        await applyAsync({
          baseCurrencyCode: row.pair.from,
          targetCurrencyCode: row.pair.to,
          date: row.preview?.fromDate ?? "",
          expectedFingerprint: row.preview?.fingerprint ?? "",
        });
        saved += 1;
        setRows((prev) =>
          prev.map((r) =>
            r.pair === row.pair ? { ...r, status: "saved" } : r,
          ),
        );
      } catch (error) {
        failed += 1;
        const message = errorMessage(
          error,
          "No se pudo guardar el tipo de cambio.",
        );
        setRows((prev) =>
          prev.map((r) =>
            r.pair === row.pair ? { ...r, status: "saveFailed", message } : r,
          ),
        );
      }
    }

    setResult({ saved, failed: failed + previewFailed });
    onSynced();
    setPhase("done");
  }

  return (
    <Dialog open={Boolean(pairs)} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>
            Sincronizar {pairs?.length ?? 0} tipos de cambio
          </DialogTitle>
          <DialogDescription>
            Se consulta la tasa de hoy en BCRP, Frankfurter y ExchangeRate-API,
            en ese orden. Nada se guarda hasta que confirmes.
          </DialogDescription>
        </DialogHeader>

        {phase === "done" ? (
          <p className="rounded-lg border border-border/60 bg-muted/40 p-3 text-sm">
            {describeBatchRun(result.saved, result.failed)}
          </p>
        ) : previewSummary ? (
          <p className="text-sm text-muted-foreground">{previewSummary}</p>
        ) : null}

        <ul className="max-h-72 space-y-1 overflow-y-auto text-xs">
          {rows.map((row) => (
            <PairRow key={`${row.pair.from}-${row.pair.to}`} row={row} />
          ))}
        </ul>

        <div className="flex justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => onOpenChange(false)}
          >
            {phase === "done" ? "Cerrar" : "Cancelar"}
          </Button>
          {phase === "preview" && !isPreviewing && readyRows.length > 0 ? (
            <Button type="button" size="sm" onClick={() => void confirm()}>
              <RefreshCwIcon className="size-3.5" />
              {readyRows.length === 1
                ? "Sincronizar 1 par"
                : `Sincronizar ${readyRows.length} pares`}
            </Button>
          ) : null}
        </div>
      </DialogContent>
    </Dialog>
  );
}

function PairRow({ row }: { row: Row }) {
  const rate = row.preview
    ? previewRateLabel(row.preview, row.pair.from, row.pair.to)
    : null;

  return (
    <li className="rounded-md border border-border/60 px-2.5 py-1.5">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <span className="font-mono">
            {row.pair.from} → {row.pair.to}
          </span>
          {rate ? (
            <p className="font-mono tabular-nums text-foreground">
              {rate.label}
            </p>
          ) : null}
        </div>
        <RowStatusLabel row={row} />
      </div>
      {row.message ? (
        <p className="mt-1 line-clamp-2 text-muted-foreground">
          {row.message}{" "}
          {row.status === "failed" || row.status === "saveFailed" ? (
            <Link
              href={`/exchange-rates/new?baseCurrencyCode=${row.pair.from}&targetCurrencyCode=${row.pair.to}`}
              className="font-medium underline underline-offset-2"
            >
              Cargar a mano
            </Link>
          ) : null}
        </p>
      ) : null}
    </li>
  );
}

function RowStatusLabel({ row }: { row: Row }) {
  switch (row.status) {
    case "previewing":
      return (
        <span className="flex items-center gap-1.5 text-muted-foreground">
          <Loader2Icon className="size-3 animate-spin" /> Consultando…
        </span>
      );
    case "ready":
      return (
        <span className="flex items-center gap-2">
          <span className="text-muted-foreground">
            {row.preview ? describePairResult(row.preview) : null}
          </span>
          <Badge variant="info">Por guardar</Badge>
        </span>
      );
    case "upToDate":
      return (
        <span className="flex items-center gap-2 text-muted-foreground">
          {row.preview ? describePairResult(row.preview) : null}
          <Badge variant="secondary">Al día</Badge>
        </span>
      );
    case "failed":
      return <Badge variant="warning">No se pudo traer</Badge>;
    case "saving":
      return (
        <span className="flex items-center gap-1.5 text-muted-foreground">
          <Loader2Icon className="size-3 animate-spin" /> Guardando…
        </span>
      );
    case "saved":
      return <Badge variant="success">Guardado</Badge>;
    case "saveFailed":
      return <Badge variant="danger">No se guardó</Badge>;
  }
}
