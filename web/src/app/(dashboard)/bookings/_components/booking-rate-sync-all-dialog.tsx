"use client";

import { RefreshCwIcon } from "lucide-react";
import Link from "next/link";
import { useEffect, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import type { components } from "@/lib/api-types";
import type { RateSyncPair } from "../../tours/_components/pricing/rate-sync-dialog";
import {
  describeBatch,
  describeBatchRun,
  describePairResult,
  previewRateLabel,
} from "../../tours/_components/pricing/rate-sync-summary";
import { useBookingRateSyncBatch } from "../_hooks/use-booking-rate-sync";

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
  bookingId: string;
  pairs: RateSyncPair[] | null;
  onOpenChange: (open: boolean) => void;
  onSynced: () => void;
};

const CONCURRENCY = 3;

export function BookingRateSyncAllDialog({
  bookingId,
  pairs,
  onOpenChange,
  onSynced,
}: Props) {
  const { previewAsync, applyAsync, errorMessage, notifySuccess } =
    useBookingRateSyncBatch(bookingId);
  const [rows, setRows] = useState<Row[]>([]);
  const [phase, setPhase] = useState<"preview" | "applying" | "done">(
    "preview",
  );
  const [result, setResult] = useState<{ saved: number; failed: number }>({
    saved: 0,
    failed: 0,
  });

  const pairKey = pairs?.map((p) => `${p.from}|${p.to}`).join(",") ?? "";

  useEffect(() => {
    if (!pairs?.length) {
      setRows([]);
      setPhase("preview");
      return;
    }

    let cancelled = false;
    setPhase("preview");
    setResult({ saved: 0, failed: 0 });
    setRows(pairs.map((pair) => ({ pair, status: "previewing" })));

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
  }, [pairKey, bookingId]);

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
    notifySuccess(saved);
    if (saved > 0) onSynced();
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
          {rows.map((row) => {
            const rate = row.preview
              ? previewRateLabel(row.preview, row.pair.from, row.pair.to)
              : null;

            return (
              <li
                key={`${row.pair.from}-${row.pair.to}`}
                className="rounded-md border border-border/60 px-2.5 py-1.5"
              >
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
                  <p className="mt-0.5 text-destructive">{row.message}</p>
                ) : null}
              </li>
            );
          })}
        </ul>

        <div className="flex flex-wrap items-center justify-end gap-2">
          {rows.some(
            (r) => r.status === "failed" || r.status === "saveFailed",
          ) ? (
            <Button
              type="button"
              variant="outline"
              size="sm"
              nativeButton={false}
              render={<Link href="/exchange-rates/new" />}
            >
              Cargar manual
            </Button>
          ) : null}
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

function RowStatusLabel({ row }: { row: Row }) {
  if (row.status === "previewing") {
    return <span className="text-muted-foreground">Consultando…</span>;
  }
  if (row.status === "saving") {
    return <span className="text-muted-foreground">Guardando…</span>;
  }
  if (row.status === "saved") {
    return (
      <span className="text-emerald-700 dark:text-emerald-300">Guardado</span>
    );
  }
  if (row.status === "failed" || row.status === "saveFailed") {
    return <span className="text-destructive">No disponible</span>;
  }
  if (row.preview) {
    return (
      <span className="text-muted-foreground">
        {describePairResult(row.preview)}
      </span>
    );
  }
  return null;
}
