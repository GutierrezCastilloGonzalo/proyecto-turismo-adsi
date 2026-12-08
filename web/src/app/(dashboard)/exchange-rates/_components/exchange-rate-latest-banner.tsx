"use client";

import {
  AlertTriangleIcon,
  ArrowRightIcon,
  CoinsIcon,
  RefreshCwIcon,
  TrendingUpIcon,
} from "lucide-react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { todayLocalISO } from "@/lib/date";

import { useLatestExchangeRate } from "../_hooks/use-exchange-rates";

const DAY_MS = 86_400_000;

function parseDateOnly(value: string): number | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim());
  if (!match) return null;
  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  if (
    !Number.isInteger(year) ||
    !Number.isInteger(month) ||
    !Number.isInteger(day) ||
    month < 1 ||
    month > 12 ||
    day < 1 ||
    day > 31
  ) {
    return null;
  }
  return Date.UTC(year, month - 1, day);
}

/** Días calendario entre hoy (Lima) y el rateDate. Null si no parseable. */
function daysSinceRateDate(rateDate: string, todayISO: string): number | null {
  const rateMs = parseDateOnly(rateDate);
  const todayMs = parseDateOnly(todayISO);
  if (rateMs === null || todayMs === null) return null;
  return Math.max(0, Math.round((todayMs - rateMs) / DAY_MS));
}

function formatStaleness(daysOld: number | null): string {
  if (daysOld === null) return "fecha no disponible";
  if (daysOld <= 0) return "hoy";
  return daysOld === 1 ? "hace 1 día" : `hace ${daysOld} días`;
}

function formatRate(value: number): string {
  return Number.isFinite(value) ? value.toFixed(4) : "—";
}

export function ExchangeRateLatestBanner() {
  const {
    data: latestRate,
    isLoading,
    isError,
    refetch,
    isFetching,
  } = useLatestExchangeRate("USD", "PEN");

  if (isLoading) {
    return (
      <div className="rounded-xl border bg-card/50 p-5 shadow-xs">
        <div className="flex items-center gap-3">
          <Skeleton className="size-10 rounded-lg" />
          <div className="space-y-2">
            <Skeleton className="h-4 w-48" />
            <Skeleton className="h-3 w-32" />
          </div>
        </div>
      </div>
    );
  }

  if (isError) {
    return (
      <div className="flex items-center justify-between rounded-xl border border-destructive/40 bg-destructive/5 p-4 text-sm">
        <div className="flex items-center gap-3">
          <div className="flex size-9 items-center justify-center rounded-lg bg-destructive/10 text-destructive">
            <AlertTriangleIcon className="size-5" />
          </div>
          <div>
            <p className="font-medium text-foreground">
              No se pudo cargar la cotización USD / PEN
            </p>
            <p className="text-xs text-muted-foreground">
              Revisa tu conexión o el estado del servicio e inténtalo de nuevo.
            </p>
          </div>
        </div>
        <Button
          variant="outline"
          size="sm"
          onClick={() => refetch()}
          disabled={isFetching}
        >
          <RefreshCwIcon data-icon="inline-start" />
          Reintentar
        </Button>
      </div>
    );
  }

  if (!latestRate) {
    return (
      <div className="flex items-center justify-between rounded-xl border border-dashed bg-muted/30 p-4 text-sm text-muted-foreground">
        <div className="flex items-center gap-3">
          <div className="flex size-9 items-center justify-center rounded-lg bg-muted text-muted-foreground">
            <CoinsIcon className="size-5" />
          </div>
          <div>
            <p className="font-medium text-foreground">
              Sin cotización reciente USD / PEN
            </p>
            <p className="text-xs">
              Registra el tipo de cambio del día para habilitar conversiones
              precisas en el panel.
            </p>
          </div>
        </div>
      </div>
    );
  }

  const buyRateNum = Number(latestRate.buyRate);
  const sellRateNum = Number(latestRate.sellRate);
  const ratesFinite =
    Number.isFinite(buyRateNum) && Number.isFinite(sellRateNum);
  const spreadNum = ratesFinite ? sellRateNum - buyRateNum : Number.NaN;
  const hasNegativeSpread = Number.isFinite(spreadNum) && spreadNum < 0;
  const targetSymbol = latestRate.targetCurrencySymbol || "S/";

  const daysOld = daysSinceRateDate(latestRate.rateDate, todayLocalISO());
  const stalenessLabel = formatStaleness(daysOld);
  const stalenessTone =
    daysOld !== null && daysOld >= 7
      ? "stale"
      : daysOld !== null && daysOld >= 3
        ? "warn"
        : "fresh";

  return (
    <div className="relative overflow-hidden rounded-xl border bg-linear-to-r from-emerald-500/10 via-background to-background p-5 shadow-xs dark:from-emerald-950/20">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3.5">
          <div className="flex size-11 items-center justify-center rounded-xl bg-emerald-500/15 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300">
            <TrendingUpIcon className="size-5" />
          </div>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-semibold text-foreground">
                Cotización Oficial Vigente
              </span>
              <Badge variant="outline" className="text-xs font-normal">
                {latestRate.baseCurrency}
                <ArrowRightIcon className="mx-1 inline size-3" />
                {latestRate.targetCurrency}
              </Badge>
              {latestRate.isActive && (
                <Badge className="bg-emerald-500/15 text-emerald-700 hover:bg-emerald-500/20 dark:bg-emerald-500/20 dark:text-emerald-300 text-xs">
                  Activa
                </Badge>
              )}
              <Badge
                variant="outline"
                className={
                  stalenessTone === "stale"
                    ? "border-red-500/40 bg-red-500/10 text-xs font-normal text-red-700 dark:text-red-300"
                    : stalenessTone === "warn"
                      ? "border-amber-500/40 bg-amber-500/10 text-xs font-normal text-amber-700 dark:text-amber-300"
                      : "text-xs font-normal"
                }
              >
                {stalenessLabel}
              </Badge>
            </div>
            <p className="text-xs text-muted-foreground">
              Fecha de vigencia:{" "}
              <span className="font-medium text-foreground">
                {latestRate.rateDate}
              </span>
            </p>
            {hasNegativeSpread && (
              <p className="mt-1 flex items-center gap-1.5 text-xs text-amber-700 dark:text-amber-300">
                <AlertTriangleIcon className="size-3.5" />
                Spread negativo: la venta es menor que la compra. Verifica los
                valores registrados.
              </p>
            )}
          </div>
        </div>

        <div className="grid grid-cols-3 gap-4 border-t pt-3 sm:border-t-0 sm:border-l sm:pl-6 sm:pt-0">
          <div>
            <p className="text-xs text-muted-foreground">Compra</p>
            <p className="text-base font-semibold font-mono text-foreground">
              {targetSymbol} {formatRate(buyRateNum)}
            </p>
          </div>
          <div>
            <p className="text-xs text-muted-foreground">Venta</p>
            <p className="text-base font-semibold font-mono text-foreground">
              {targetSymbol} {formatRate(sellRateNum)}
            </p>
          </div>
          <div>
            <p className="text-xs text-muted-foreground">Spread</p>
            <p
              className={
                hasNegativeSpread
                  ? "text-base font-semibold font-mono text-amber-700 dark:text-amber-300"
                  : "text-base font-semibold font-mono text-muted-foreground"
              }
            >
              {targetSymbol} {formatRate(spreadNum)}
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
