"use client";

import { AlertTriangleIcon, RotateCcwIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import type { FetchErrorResponse } from "@/lib/api";

/**
 * Una petición fallida no puede verse igual que una lista vacía: sin esto, un 403 o un 500 se
 * leían como "no hay nada que cobrar", que es una conclusión de negocio equivocada.
 */
export function QueryError({
  error,
  onRetry,
}: {
  error: unknown;
  onRetry: () => void;
}) {
  const err = error as FetchErrorResponse | undefined;
  const status = (error as { status?: number } | undefined)?.status;

  return (
    <div className="flex flex-col items-center gap-3 rounded-xl border border-destructive/40 bg-destructive/5 px-4 py-10 text-center">
      <AlertTriangleIcon className="size-6 text-destructive" />
      <div className="space-y-1">
        <p className="text-sm font-medium">No se pudo cargar la información</p>
        <p className="max-w-md text-xs text-muted-foreground">
          {err?.message ?? "Error inesperado al consultar el servidor."}
          {status ? ` (HTTP ${status})` : ""}
        </p>
      </div>
      <Button type="button" variant="outline" size="sm" onClick={onRetry}>
        <RotateCcwIcon className="size-4" />
        Reintentar
      </Button>
    </div>
  );
}
