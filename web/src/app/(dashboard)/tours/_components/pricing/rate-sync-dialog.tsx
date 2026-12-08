"use client";

import { Loader2Icon, RefreshCwIcon } from "lucide-react";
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
import { useTourTariffRateSync } from "../../_hooks/use-tour-tariff";
import { describeRateSyncPreview, previewRateLabel } from "./rate-sync-summary";

export type RateSyncPair = { from: string; to: string };

type Preview = components["schemas"]["ExchangeRateSyncPreviewResponse"];

type Props = {
  tourId: string;
  pair: RateSyncPair | null;
  onOpenChange: (open: boolean) => void;
  /** Se llama con la fecha sincronizada para recalcular con ella. */
  onSynced: (rateDate: string) => void;
};

/**
 * Trae la tasa de hoy del par desde las fuentes (BCRP, Frankfurter, ExchangeRate-API):
 * primero muestra qué va a guardar y solo guarda al confirmar.
 */
export function RateSyncDialog({
  tourId,
  pair,
  onOpenChange,
  onSynced,
}: Props) {
  const {
    previewAsync,
    applyAsync,
    previewErrorMessage,
    isPreviewing,
    isApplying,
  } = useTourTariffRateSync(tourId);
  const [preview, setPreview] = useState<Preview | null>(null);
  const [failure, setFailure] = useState<string | null>(null);

  useEffect(() => {
    setPreview(null);
    setFailure(null);
    if (!pair) return;
    previewAsync(pair.from, pair.to)
      .then((p) => setPreview(p as Preview))
      .catch((error) => setFailure(previewErrorMessage(error)));
  }, [pair?.from, pair?.to]);

  const summary =
    pair && preview
      ? describeRateSyncPreview(preview, pair.from, pair.to)
      : null;
  const rate =
    pair && preview ? previewRateLabel(preview, pair.from, pair.to) : null;

  async function confirm() {
    if (!pair || !preview) return;
    await applyAsync({
      baseCurrencyCode: pair.from,
      targetCurrencyCode: pair.to,
      date: preview.fromDate,
      expectedFingerprint: preview.fingerprint,
    });
    onSynced(preview.fromDate);
    onOpenChange(false);
  }

  return (
    <Dialog open={Boolean(pair)} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>
            Sincronizar {pair ? `${pair.from} → ${pair.to}` : "tipo de cambio"}
          </DialogTitle>
          <DialogDescription>
            Se consulta la tasa de hoy en BCRP, Frankfurter y ExchangeRate-API,
            en ese orden.
          </DialogDescription>
        </DialogHeader>

        {isPreviewing ? (
          <p className="flex items-center gap-2 py-4 text-sm text-muted-foreground">
            <Loader2Icon className="size-4 animate-spin" /> Consultando fuentes…
          </p>
        ) : failure ? (
          <div className="space-y-2 rounded-lg border border-amber-500/40 bg-amber-500/10 p-3 text-xs text-amber-700 dark:text-amber-400">
            <p>{failure}</p>
            {pair ? (
              <Link
                href={`/exchange-rates/new?baseCurrencyCode=${pair.from}&targetCurrencyCode=${pair.to}`}
                className="font-medium underline underline-offset-2"
              >
                Cargarlo a mano
              </Link>
            ) : null}
          </div>
        ) : summary ? (
          <div className="space-y-1 py-2">
            <p className="text-sm">{summary.text}</p>
            {rate ? (
              <p className="font-mono text-sm tabular-nums">{rate.label}</p>
            ) : null}
          </div>
        ) : null}

        <div className="flex justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => onOpenChange(false)}
          >
            Cancelar
          </Button>
          {summary?.canApply ? (
            <Button
              type="button"
              size="sm"
              disabled={isApplying}
              onClick={() => void confirm()}
            >
              {isApplying ? (
                <Loader2Icon className="size-3.5 animate-spin" />
              ) : (
                <RefreshCwIcon className="size-3.5" />
              )}
              Confirmar
            </Button>
          ) : summary && preview ? (
            <Button
              type="button"
              size="sm"
              onClick={() => {
                onSynced(preview.fromDate);
                onOpenChange(false);
              }}
            >
              Usar esta fecha
            </Button>
          ) : null}
        </div>
      </DialogContent>
    </Dialog>
  );
}
