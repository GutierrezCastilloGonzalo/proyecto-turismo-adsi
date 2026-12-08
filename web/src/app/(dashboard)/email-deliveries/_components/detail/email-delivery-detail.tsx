"use client";

import { ArrowLeftIcon, ExternalLinkIcon, MailOpenIcon } from "lucide-react";
import Link from "next/link";
import { useSyncExternalStore } from "react";

import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { formatInLocal } from "@/lib/date";

import type { EmailDeliveryDetail as EmailDeliveryDetailDto } from "../../_types/email-deliveries.types";
import { EmailDeliveryStatusBadge } from "../list/email-delivery-status-badge";
import { EmailDeliveryHtmlPreview } from "../preview/email-delivery-html-preview";

type Props = {
  deliveryId: string | undefined;
  detail: EmailDeliveryDetailDto | undefined;
  isLoading: boolean;
  isError: boolean;
  onRetry: () => void;
  onClose: () => void;
};

export function EmailDeliveryDetail({
  deliveryId,
  detail,
  isLoading,
  isError,
  onRetry,
  onClose,
}: Props) {
  const isWideScreen = useIsWideScreen();

  return (
    <>
      <aside className="hidden min-w-0 rounded-xl border bg-card xl:block">
        {deliveryId ? (
          <DetailContent
            detail={detail}
            isLoading={isLoading}
            isError={isError}
            onRetry={onRetry}
            onClose={onClose}
            desktop
          />
        ) : (
          <DetailPlaceholder />
        )}
      </aside>

      {!isWideScreen ? (
        <Sheet
          open={Boolean(deliveryId)}
          onOpenChange={(open) => !open && onClose()}
        >
          <SheetContent
            side="right"
            className="w-full overflow-y-auto sm:max-w-lg"
          >
            <SheetHeader className="border-b px-5 py-4">
              <SheetTitle>Detalle de entrega</SheetTitle>
              <SheetDescription>
                Trazabilidad y diagnóstico del mensaje seleccionado.
              </SheetDescription>
            </SheetHeader>
            <div className="px-5 pb-6">
              <DetailContent
                detail={detail}
                isLoading={isLoading}
                isError={isError}
                onRetry={onRetry}
                onClose={onClose}
              />
            </div>
          </SheetContent>
        </Sheet>
      ) : null}
    </>
  );
}

function DetailContent({
  detail,
  isLoading,
  isError,
  onRetry,
  onClose,
  desktop = false,
}: {
  detail: EmailDeliveryDetailDto | undefined;
  isLoading: boolean;
  isError: boolean;
  onRetry: () => void;
  onClose: () => void;
  desktop?: boolean;
}) {
  if (isLoading) {
    return (
      <div className="space-y-4 p-5">
        <Skeleton className="h-8 w-3/4" />
        <Skeleton className="h-20 w-full" />
        <Skeleton className="h-32 w-full" />
      </div>
    );
  }

  if (isError || !detail) {
    return (
      <div className="space-y-3 p-5">
        <p className="text-sm font-medium">No se pudo cargar el detalle</p>
        <p className="text-xs text-muted-foreground">
          La entrega puede haber cambiado o ya no estar disponible.
        </p>
        <Button variant="outline" size="sm" onClick={onClose}>
          <ArrowLeftIcon />
          Volver a la bandeja
        </Button>
      </div>
    );
  }

  return (
    <div className={desktop ? "space-y-5 p-5" : "space-y-5 pt-5"}>
      {desktop ? (
        <div className="flex items-center justify-between gap-3">
          <p className="text-xs font-medium uppercase tracking-widest text-muted-foreground">
            Lectura de entrega
          </p>
          <Button
            variant="ghost"
            size="icon-sm"
            onClick={onClose}
            aria-label="Cerrar detalle"
          >
            <ArrowLeftIcon />
          </Button>
        </div>
      ) : null}

      <div className="flex items-start gap-3">
        <div className="flex size-10 shrink-0 items-center justify-center rounded-lg border bg-muted">
          <MailOpenIcon
            className="size-5 text-muted-foreground"
            aria-hidden="true"
          />
        </div>
        <div className="min-w-0 flex-1">
          <h2 className="text-base font-semibold leading-tight">
            {detail.messageTypeLabel || detail.messageTypeCode}
          </h2>
          <p className="mt-1 font-mono text-[11px] text-muted-foreground">
            {detail.messageTypeCode}
          </p>
        </div>
        <EmailDeliveryStatusBadge status={detail.status} />
      </div>

      <dl className="grid grid-cols-2 gap-x-4 gap-y-4 border-y py-4 text-sm">
        <DetailField
          label="Destinatario"
          value={detail.maskedRecipient || "No disponible"}
        />
        <DetailField
          label="Intentos"
          value={`${Number(detail.attemptCount)}/${Number(detail.maxAttempts)}`}
        />
        <DetailField label="Creado" value={dateLabel(detail.createdAt)} />
        <DetailField
          label="Último intento"
          value={dateLabel(detail.lastAttemptAt)}
        />
        <DetailField
          label="Próximo intento"
          value={dateLabel(detail.nextAttemptAt)}
        />
        <DetailField label="Enviado" value={dateLabel(detail.sentAt)} />
      </dl>

      {detail.lastErrorLabel ? (
        <div className="border-l-2 border-destructive pl-3 text-sm">
          <p className="font-medium text-destructive">Último error</p>
          <p className="mt-1 text-muted-foreground">{detail.lastErrorLabel}</p>
          {detail.lastErrorCode ? (
            <p className="mt-1 font-mono text-xs text-muted-foreground">
              {detail.lastErrorCode}
            </p>
          ) : null}
        </div>
      ) : null}

      {detail.skipReasonLabel ? (
        <div className="border-l-2 border-border pl-3 text-sm">
          <p className="font-medium">Entrega omitida</p>
          <p className="mt-1 text-muted-foreground">{detail.skipReasonLabel}</p>
        </div>
      ) : null}

      <div className="space-y-2 text-xs text-muted-foreground">
        <p>
          Reintentos manuales:{" "}
          <span className="font-medium text-foreground">
            {Number(detail.manualRetryCount)}
          </span>
        </p>
        {detail.lastManualRetryActor ? (
          <p>
            Última intervención: {detail.lastManualRetryActor.displayName} ·{" "}
            {dateLabel(detail.lastManualRetryAt)}
          </p>
        ) : null}
      </div>

      <details className="group border-t pt-4">
        <summary className="flex cursor-pointer list-none items-center justify-between gap-3 text-sm font-medium marker:hidden">
          <span>Contenido enviado</span>
          <span className="text-xs font-normal text-muted-foreground group-open:hidden">
            Ver previsualización
          </span>
          <span className="hidden text-xs font-normal text-muted-foreground group-open:inline">
            Ocultar
          </span>
        </summary>
        <div className="mt-3">
          <EmailDeliveryHtmlPreview
            html={detail.contentPreview?.html}
            title={`Contenido enviado: ${detail.messageTypeLabel || detail.messageTypeCode}`}
            onRetry={onRetry}
          />
        </div>
      </details>

      {detail.relatedEntityType.toLowerCase() === "reservation" ? (
        <Button
          variant="outline"
          size="sm"
          nativeButton={false}
          render={
            <Link
              href={`/reservations/${detail.relatedEntityId}`}
              prefetch={false}
            />
          }
        >
          Abrir reserva relacionada
          <ExternalLinkIcon />
        </Button>
      ) : null}
    </div>
  );
}

function DetailField({ label, value }: { label: string; value: string }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="mt-1 truncate font-medium text-foreground">{value}</dd>
    </div>
  );
}

function DetailPlaceholder() {
  return (
    <div className="flex min-h-80 flex-col items-center justify-center px-6 py-12 text-center">
      <div className="mb-3 flex size-11 items-center justify-center rounded-xl border bg-muted">
        <MailOpenIcon
          className="size-5 text-muted-foreground"
          aria-hidden="true"
        />
      </div>
      <p className="text-sm font-semibold">Selecciona una entrega</p>
      <p className="mt-1 max-w-xs text-xs text-muted-foreground">
        Abre cualquier fila para revisar su trazabilidad sin salir de la
        bandeja.
      </p>
    </div>
  );
}

function dateLabel(value: string | null): string {
  return value ? formatInLocal(value, "d MMM yyyy, HH:mm") : "—";
}

function useIsWideScreen(): boolean {
  return useSyncExternalStore(
    (onStoreChange) => {
      const mediaQuery = window.matchMedia("(min-width: 1280px)");
      mediaQuery.addEventListener("change", onStoreChange);
      return () => mediaQuery.removeEventListener("change", onStoreChange);
    },
    () => window.matchMedia("(min-width: 1280px)").matches,
    () => false,
  );
}
