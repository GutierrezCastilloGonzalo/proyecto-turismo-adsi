"use client";

import { QueryErrorResetBoundary } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { ErrorBoundary, type FallbackProps } from "react-error-boundary";

import { Button } from "@/components/ui/button";

function DetailQueryError({
  error,
  resetErrorBoundary,
  label,
}: FallbackProps & { label: string }) {
  return (
    <div className="rounded-lg border border-destructive/30 bg-destructive/5 p-6 text-sm">
      <p className="font-medium text-destructive">No se pudo cargar {label}.</p>
      <p className="mt-1 text-muted-foreground">
        {(error as Error)?.message || "Error de red o del servidor."}
      </p>
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="mt-4"
        onClick={resetErrorBoundary}
      >
        Reintentar
      </Button>
    </div>
  );
}

export function QueryPageErrorBoundary({
  children,
  label = "el detalle",
}: {
  children: ReactNode;
  label?: string;
}) {
  return (
    <QueryErrorResetBoundary>
      {({ reset }) => (
        <ErrorBoundary
          onReset={reset}
          fallbackRender={(props) => (
            <DetailQueryError {...props} label={label} />
          )}
        >
          {children}
        </ErrorBoundary>
      )}
    </QueryErrorResetBoundary>
  );
}
