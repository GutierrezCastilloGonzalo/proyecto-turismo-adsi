"use client";

import { AlertTriangleIcon, Loader2Icon, RefreshCwIcon } from "lucide-react";
import { useEffect, useState } from "react";

import { CurrencySearchField } from "@/components/common/currency-search-field";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

import {
  useExchangeRateSyncApply,
  useExchangeRateSyncPreview,
  useExchangeRateSyncSource,
  useExchangeRateSyncStatus,
} from "../../_hooks/use-exchange-rate-sync";

type SyncPreview = components["schemas"]["ExchangeRateSyncPreviewResponse"];

type ExchangeRateSyncDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

type CurrencyPick = { id: string; code: string } | null;

function formatDate(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", {
      dateStyle: "medium",
      timeZone: "America/Lima",
    }).format(new Date(`${value}T00:00:00`));
  } catch {
    return value;
  }
}

export function ExchangeRateSyncDialog({
  open,
  onOpenChange,
}: ExchangeRateSyncDialogProps) {
  const [preview, setPreview] = useState<SyncPreview | null>(null);
  const [baseCurrency, setBaseCurrency] = useState<CurrencyPick>(null);
  const [targetCurrency, setTargetCurrency] = useState<CurrencyPick>(null);

  // Precarga USD/PEN como default visible — el backend ya asume ese par si no se manda
  // ninguno, esto sólo evita que los selectores arranquen vacíos.
  const wantsDefaultPair = open && !baseCurrency && !targetCurrency;
  const defaultUsdQuery = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: {
        query: { Page: 1, PageSize: 1, Search: "USD", IsActive: true },
      },
    },
    { enabled: wantsDefaultPair },
  );
  const defaultPenQuery = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: {
        query: { Page: 1, PageSize: 1, Search: "PEN", IsActive: true },
      },
    },
    { enabled: wantsDefaultPair },
  );
  useEffect(() => {
    if (!wantsDefaultPair) return;
    const usd = defaultUsdQuery.data?.items?.[0];
    const pen = defaultPenQuery.data?.items?.[0];
    if (usd?.id && usd.code === "USD")
      setBaseCurrency({ id: usd.id, code: "USD" });
    if (pen?.id && pen.code === "PEN")
      setTargetCurrency({ id: pen.id, code: "PEN" });
  }, [wantsDefaultPair, defaultUsdQuery.data, defaultPenQuery.data]);

  const baseCode = baseCurrency?.code ?? "USD";
  const targetCode = targetCurrency?.code ?? "PEN";

  const { data: status } = useExchangeRateSyncStatus(
    open,
    baseCode,
    targetCode,
  );
  const { data: sourceInfo, isLoading: isLoadingSource } =
    useExchangeRateSyncSource(baseCode, targetCode);
  const { preview: runPreview, isPending: isPreviewing } =
    useExchangeRateSyncPreview();
  const { apply: runApply, isPending: isApplying } = useExchangeRateSyncApply();

  function handleOpenChange(next: boolean) {
    if (!next) {
      setPreview(null);
      setBaseCurrency(null);
      setTargetCurrency(null);
    }
    onOpenChange(next);
  }

  function handlePairChange() {
    setPreview(null);
  }

  async function handlePreview() {
    const result = await runPreview({
      params: {
        query: { baseCurrencyCode: baseCode, targetCurrencyCode: targetCode },
      },
    });
    setPreview(result);
  }

  async function handleApply() {
    if (!preview) return;
    await runApply({
      body: {
        from: preview.fromDate,
        to: preview.toDate,
        expectedFingerprint: preview.fingerprint,
        baseCurrencyCode: baseCode,
        targetCurrencyCode: targetCode,
      },
    });
    setPreview(null);
    onOpenChange(false);
  }

  const isPending = isPreviewing || isApplying;
  const sourceName = sourceInfo?.sourceName ?? null;
  const canPreview = !isLoadingSource && Boolean(sourceName);

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Sincronizar tipo de cambio</DialogTitle>
          <DialogDescription>
            Trae cotizaciones oficiales desde la fuente que cubra el par
            elegido. Previsualizá antes de aplicar.
          </DialogDescription>
        </DialogHeader>

        <div className="grid grid-cols-2 gap-3">
          <CurrencySearchField
            label="Moneda base"
            value={baseCurrency?.id ?? null}
            onValueChange={(id, item) => {
              setBaseCurrency(id && item ? { id, code: item.code } : null);
              handlePairChange();
            }}
          />
          <CurrencySearchField
            label="Moneda destino"
            value={targetCurrency?.id ?? null}
            onValueChange={(id, item) => {
              setTargetCurrency(id && item ? { id, code: item.code } : null);
              handlePairChange();
            }}
          />
        </div>

        {isLoadingSource ? null : sourceName ? (
          <Badge variant="secondary" className="w-fit">
            Fuente: {sourceName}
          </Badge>
        ) : (
          <p className="text-xs text-muted-foreground">
            Ningún proveedor cubre {baseCode}/{targetCode} — cargalo manualmente
            en la tabla.
          </p>
        )}

        {status?.finishedAt ? (
          <p className="text-xs text-muted-foreground">
            Última sincronización de este par:{" "}
            {new Intl.DateTimeFormat("es-PE", {
              dateStyle: "medium",
              timeStyle: "short",
              timeZone: "America/Lima",
            }).format(new Date(status.finishedAt))}{" "}
            ({status.status === "Applied" ? "aplicada" : status.status})
          </p>
        ) : null}

        {preview ? (
          <div className="space-y-3">
            <p className="text-xs text-muted-foreground">
              Rango: {formatDate(preview.fromDate)} —{" "}
              {formatDate(preview.toDate)}
            </p>
            <div className="grid grid-cols-3 gap-2">
              <div className="rounded-lg border bg-muted/40 p-3 text-center">
                <div className="text-2xl font-semibold tabular-nums">
                  {preview.created}
                </div>
                <div className="text-xs text-muted-foreground">Nuevas</div>
              </div>
              <div className="rounded-lg border bg-muted/40 p-3 text-center">
                <div className="text-2xl font-semibold tabular-nums">
                  {preview.updated}
                </div>
                <div className="text-xs text-muted-foreground">
                  Actualizadas
                </div>
              </div>
              <div className="rounded-lg border bg-muted/40 p-3 text-center">
                <div className="text-2xl font-semibold tabular-nums">
                  {preview.unchanged}
                </div>
                <div className="text-xs text-muted-foreground">Sin cambios</div>
              </div>
            </div>

            <div className="flex items-start gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 p-3 text-xs text-amber-700 dark:text-amber-400">
              <AlertTriangleIcon className="size-4 shrink-0" />
              <span>
                Si la fuente cambió desde este preview, aplicar va a rechazar el
                pedido y vas a tener que previsualizar de nuevo.
              </span>
            </div>
          </div>
        ) : (
          <p className="text-sm text-muted-foreground">
            Todavía no hay un preview. Comprobá los cambios para ver el rango y
            el diff antes de aplicar.
          </p>
        )}

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            disabled={isPending || !canPreview}
            onClick={handlePreview}
          >
            {isPreviewing ? (
              <Loader2Icon className="animate-spin" data-icon="inline-start" />
            ) : (
              <RefreshCwIcon data-icon="inline-start" />
            )}
            Comprobar cambios
          </Button>
          <Button
            type="button"
            disabled={!preview || isPending}
            onClick={handleApply}
          >
            {isApplying ? (
              <Loader2Icon className="animate-spin" data-icon="inline-start" />
            ) : null}
            Aplicar actualización
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
