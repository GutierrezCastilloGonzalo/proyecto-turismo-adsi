"use client";

import { AlertCircleIcon, RefreshCwIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

type Props = {
  html: string | null | undefined;
  title: string;
  isLoading?: boolean;
  isError?: boolean;
  onRetry?: () => void;
};

/**
 * Renders the backend snapshot in an isolated document context. The email is
 * never merged into the application's DOM and sandbox deliberately grants no
 * script, form, popup, or top-navigation capabilities.
 */
export function EmailDeliveryHtmlPreview({
  html,
  title,
  isLoading = false,
  isError = false,
  onRetry,
}: Props) {
  if (isLoading) {
    return (
      <div
        className="space-y-3 rounded-lg border bg-background p-4"
        aria-busy="true"
        role="status"
        aria-label="Cargando previsualización del correo"
      >
        <Skeleton className="h-4 w-2/5" />
        <Skeleton className="h-[min(52vh,32rem)] w-full" />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="flex min-h-40 flex-col items-center justify-center gap-3 rounded-lg border border-destructive/25 bg-destructive/5 px-5 py-8 text-center">
        <AlertCircleIcon
          className="size-5 text-destructive"
          aria-hidden="true"
        />
        <div className="space-y-1">
          <p className="text-sm font-medium">No se pudo cargar el correo</p>
          <p className="text-xs text-muted-foreground">
            El contenido puede haber quedado fuera de tu sede activa.
          </p>
        </div>
        {onRetry ? (
          <Button type="button" variant="outline" size="sm" onClick={onRetry}>
            <RefreshCwIcon />
            Reintentar
          </Button>
        ) : null}
      </div>
    );
  }

  if (!html) {
    return (
      <div className="flex min-h-40 items-center justify-center rounded-lg border bg-muted/25 px-5 py-8 text-center text-sm text-muted-foreground">
        Esta entrega no tiene un contenido HTML disponible.
      </div>
    );
  }

  return (
    <div className="overflow-hidden rounded-lg border bg-muted/20 p-2 sm:p-3">
      <iframe
        title={title}
        srcDoc={html}
        sandbox=""
        referrerPolicy="no-referrer"
        loading="lazy"
        className="h-[min(64vh,44rem)] min-h-[24rem] w-full rounded-md border bg-white"
      />
      <p className="px-1 pt-2 text-[11px] text-muted-foreground">
        Contenido histórico enviado por el hotel. Los enlaces y formularios
        permanecen desactivados.
      </p>
    </div>
  );
}
