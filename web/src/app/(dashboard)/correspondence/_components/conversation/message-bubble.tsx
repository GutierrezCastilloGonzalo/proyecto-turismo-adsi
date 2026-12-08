"use client";

import { AlertTriangleIcon, ClockIcon, PaperclipIcon } from "lucide-react";

import { formatInLocal } from "@/lib/date";
import { cn } from "@/lib/utils";

import type { ThreadMessage } from "../../_types/correspondence.types";

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  const kb = bytes / 1024;
  if (kb < 1024) return `${kb.toFixed(0)} KB`;
  return `${(kb / 1024).toFixed(1)} MB`;
}

export function MessageBubble({ message }: { message: ThreadMessage }) {
  const isOutbound = message.direction === "Outbound";
  const attachments = message.attachments ?? [];

  return (
    <div
      className={cn(
        "flex flex-col gap-1",
        isOutbound ? "items-end" : "items-start",
      )}
    >
      <div
        className={cn(
          "max-w-[85%] rounded-2xl px-4 py-2.5 text-sm whitespace-pre-wrap",
          isOutbound
            ? "rounded-br-sm bg-primary text-primary-foreground"
            : "rounded-bl-sm bg-muted text-foreground",
        )}
      >
        {message.bodyText}

        {attachments.length > 0 ? (
          <div
            className={cn(
              "mt-2 flex flex-col gap-1.5 border-t pt-2",
              isOutbound
                ? "border-primary-foreground/20"
                : "border-foreground/10",
            )}
          >
            {attachments.map((attachment) =>
              attachment.storageUrl ? (
                <a
                  key={attachment.id}
                  href={attachment.storageUrl}
                  target="_blank"
                  rel="noreferrer"
                  className={cn(
                    "flex items-center gap-2 rounded-lg px-2 py-1.5 text-xs underline-offset-2 hover:underline",
                    isOutbound
                      ? "bg-primary-foreground/10"
                      : "bg-background/60",
                  )}
                >
                  <PaperclipIcon className="size-3.5 shrink-0" />
                  <span className="min-w-0 flex-1 truncate">
                    {attachment.fileName}
                  </span>
                  <span className="shrink-0 opacity-70">
                    {formatFileSize(Number(attachment.sizeBytes))}
                  </span>
                </a>
              ) : (
                <div
                  key={attachment.id}
                  className={cn(
                    "flex items-center gap-2 rounded-lg px-2 py-1.5 text-xs opacity-70",
                    isOutbound
                      ? "bg-primary-foreground/10"
                      : "bg-background/60",
                  )}
                >
                  <PaperclipIcon className="size-3.5 shrink-0" />
                  <span className="min-w-0 flex-1 truncate">
                    {attachment.fileName}
                  </span>
                  <span className="shrink-0">No disponible</span>
                </div>
              ),
            )}
          </div>
        ) : null}
      </div>
      <div className="flex items-center gap-1.5 px-1 text-xs text-muted-foreground">
        {message.status === "Queued" ? (
          <>
            <ClockIcon className="size-3" />
            Enviando…
          </>
        ) : message.status === "Failed" ? (
          <>
            <AlertTriangleIcon className="size-3 text-destructive" />
            <span className="text-destructive">No se pudo enviar</span>
          </>
        ) : message.sentAt ? (
          formatInLocal(message.sentAt, "d MMM yyyy, HH:mm")
        ) : null}
      </div>
    </div>
  );
}
