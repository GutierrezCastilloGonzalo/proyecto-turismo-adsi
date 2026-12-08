"use client";

import { AlertTriangleIcon, Loader2Icon, RefreshCwIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import type { components } from "@/lib/api-types";

import {
  useCurrencyCatalogSyncApply,
  useCurrencyCatalogSyncPreview,
  useCurrencyCatalogSyncStatus,
} from "../../_hooks/use-currency-catalog-sync";

type SyncPreview = components["schemas"]["CurrencyCatalogSyncPreviewResponse"];

type CurrencySyncDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

const STAT_TILES: {
  key: keyof SyncPreview;
  label: string;
}[] = [
  { key: "created", label: "Nuevas" },
  { key: "updated", label: "Actualizadas" },
  { key: "markedWithdrawn", label: "Retiradas" },
  { key: "needsReview", label: "En revisión" },
];

export function CurrencySyncDialog({
  open,
  onOpenChange,
}: CurrencySyncDialogProps) {
  const [preview, setPreview] = useState<SyncPreview | null>(null);
  const { data: status } = useCurrencyCatalogSyncStatus(open);
  const { preview: runPreview, isPending: isPreviewing } =
    useCurrencyCatalogSyncPreview();
  const { apply: runApply, isPending: isApplying } =
    useCurrencyCatalogSyncApply();

  function handleOpenChange(next: boolean) {
    if (!next) setPreview(null);
    onOpenChange(next);
  }

  async function handlePreview() {
    const result = await runPreview({});
    setPreview(result);
  }

  async function handleApply() {
    if (!preview) return;
    await runApply({
      body: { expectedFingerprint: preview.fingerprint },
    });
    setPreview(null);
    onOpenChange(false);
  }

  const isPending = isPreviewing || isApplying;

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Sincronizar catálogo ISO 4217</DialogTitle>
          <DialogDescription>
            Trae los cambios de la fuente oficial (SIX Interbank Clearing).
            Previsualizá antes de aplicar.
          </DialogDescription>
        </DialogHeader>

        {status?.finishedAt ? (
          <p className="text-xs text-muted-foreground">
            Última sincronización:{" "}
            {new Intl.DateTimeFormat("es-PE", {
              dateStyle: "medium",
              timeStyle: "short",
            }).format(new Date(status.finishedAt))}{" "}
            ({status.status === "Applied" ? "aplicada" : status.status})
          </p>
        ) : null}

        {preview ? (
          <div className="space-y-3">
            <div className="grid grid-cols-2 gap-2">
              {STAT_TILES.map((tile) => (
                <div
                  key={tile.key}
                  className="rounded-lg border bg-muted/40 p-3 text-center"
                >
                  <div className="text-2xl font-semibold tabular-nums">
                    {String(preview[tile.key])}
                  </div>
                  <div className="text-xs text-muted-foreground">
                    {tile.label}
                  </div>
                </div>
              ))}
            </div>

            <div className="flex items-start gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 p-3 text-xs text-amber-700 dark:text-amber-400">
              <AlertTriangleIcon className="size-4 shrink-0" />
              <span>
                Si el catálogo oficial cambió desde este preview, aplicar va a
                rechazar el pedido y vas a tener que previsualizar de nuevo.
              </span>
            </div>

            {preview.sampleChangedCodes.length > 0 ? (
              <p className="text-xs text-muted-foreground">
                Ejemplos: {preview.sampleChangedCodes.slice(0, 10).join(", ")}
                {preview.sampleChangedCodes.length > 10 ? "…" : ""}
              </p>
            ) : null}
          </div>
        ) : (
          <p className="text-sm text-muted-foreground">
            Todavía no hay un preview. Comprobá los cambios para ver el diff
            antes de aplicar.
          </p>
        )}

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            disabled={isPending}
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
