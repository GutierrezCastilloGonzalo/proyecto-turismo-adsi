"use client";

import {
  ArrowUpRightIcon,
  CalendarDaysIcon,
  EyeIcon,
  RotateCcwIcon,
} from "lucide-react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { formatInLocal } from "@/lib/date";

import type { EmailDeliveryListItem as EmailDeliveryListItemDto } from "../../_types/email-deliveries.types";
import { EmailDeliveryStatusBadge } from "./email-delivery-status-badge";

type Props = {
  delivery: EmailDeliveryListItemDto;
  canRetry: boolean;
  selected: boolean;
  onOpen: (id: string) => void;
  onRetry: (id: string) => void;
};

export function EmailDeliveryListItem({
  delivery,
  canRetry,
  selected,
  onOpen,
  onRetry,
}: Props) {
  const entityLabel = delivery.relatedEntityType.toLowerCase();
  const activity =
    delivery.lastAttemptAt ?? delivery.sentAt ?? delivery.createdAt;

  return (
    <article
      className={`group border-b px-4 py-3 transition-colors last:border-0 ${
        selected ? "bg-accent/60" : "hover:bg-muted/40"
      }`}
      data-testid="email-delivery-row"
    >
      <div className="flex items-center gap-3">
        <div className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-lg border bg-muted/60 text-muted-foreground">
          <MailMark status={delivery.status.value} />
        </div>

        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-semibold text-foreground">
                {delivery.messageTypeLabel || delivery.messageTypeCode}
              </p>
              <p className="mt-0.5 truncate font-mono text-[11px] text-muted-foreground">
                {delivery.messageTypeCode}
              </p>
            </div>
            <EmailDeliveryStatusBadge status={delivery.status} />
          </div>

          <div className="mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
            <span>
              {delivery.maskedRecipient || "Destinatario no disponible"}
            </span>
            <span className="inline-flex items-center gap-1">
              <CalendarDaysIcon className="size-3" aria-hidden="true" />
              {formatInLocal(activity, "d MMM yyyy, HH:mm")}
            </span>
            <span>
              {Number(delivery.attemptCount)}/{Number(delivery.maxAttempts)}{" "}
              intentos
            </span>
            {Number(delivery.manualRetryCount) > 0 ? (
              <Badge variant="outline" className="h-5 px-1.5 text-[10px]">
                {Number(delivery.manualRetryCount)} manual
              </Badge>
            ) : null}
          </div>

          <div className="mt-2 flex flex-wrap items-center gap-2">
            <span className="text-xs text-muted-foreground">
              {entityLabel === "reservation"
                ? "Reserva relacionada"
                : entityLabel}
            </span>
            <span className="min-w-0 max-w-full truncate font-mono text-[11px] text-muted-foreground/80">
              {delivery.relatedEntityId}
            </span>
            {delivery.lastErrorLabel ? (
              <span className="truncate text-xs text-destructive">
                {delivery.lastErrorLabel}
              </span>
            ) : null}
          </div>
        </div>

        <div className="flex shrink-0 items-center gap-1 opacity-100 transition-opacity sm:opacity-0 sm:group-hover:opacity-100 sm:group-focus-within:opacity-100">
          <Button
            variant={selected ? "secondary" : "ghost"}
            size="icon-sm"
            aria-label="Ver detalle de entrega"
            onClick={() => onOpen(delivery.id)}
          >
            <EyeIcon />
          </Button>
          {canRetry && delivery.canRetry ? (
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label="Reintentar entrega"
              onClick={() => onRetry(delivery.id)}
            >
              <RotateCcwIcon />
            </Button>
          ) : null}
        </div>
      </div>
    </article>
  );
}

function MailMark({
  status,
}: {
  status: EmailDeliveryListItemDto["status"]["value"];
}) {
  if (status === "Failed")
    return <ArrowUpRightIcon className="size-4 rotate-45" />;
  if (status === "Sent")
    return <span className="size-2 rounded-full bg-emerald-500" />;
  if (status === "RetryScheduled") return <RotateCcwIcon className="size-4" />;
  return <span className="size-2 rounded-full bg-primary" />;
}
