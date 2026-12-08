"use client";

import { Badge } from "@/components/ui/badge";
import { formatInLocal } from "@/lib/date";
import { cn } from "@/lib/utils";

import type { ThreadListItem } from "../../_types/correspondence.types";

type Props = {
  thread: ThreadListItem;
  isActive: boolean;
  onClick: () => void;
};

export function ThreadListItemRow({ thread, isActive, onClick }: Props) {
  const unreadCount = Number(thread.unreadCount);
  const hasUnread = unreadCount > 0;
  const isLastFromUs = thread.lastMessageDirection === "Outbound";
  const preview = thread.lastMessagePreview
    ? `${isLastFromUs ? "Tú: " : ""}${thread.lastMessagePreview}`
    : "Sin mensajes todavía";

  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        "flex w-full items-start gap-2.5 rounded-lg px-2.5 py-2.5 text-left transition-colors hover:bg-muted",
        isActive && "bg-muted",
      )}
    >
      <div
        aria-hidden="true"
        className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-full bg-primary/10 text-sm font-semibold text-primary"
      >
        {thread.participantEmail.charAt(0).toUpperCase()}
      </div>

      <div className="min-w-0 flex-1">
        <div className="flex items-center justify-between gap-2">
          <span
            className={cn(
              "truncate text-sm",
              hasUnread ? "font-semibold" : "font-medium",
            )}
          >
            {thread.subject || "(sin asunto)"}
          </span>
          <span className="shrink-0 text-xs text-muted-foreground">
            {formatInLocal(thread.lastMessageAt, "d MMM, HH:mm")}
          </span>
        </div>

        <p className="truncate text-xs text-muted-foreground">
          {thread.participantEmail}
        </p>

        <div className="mt-0.5 flex items-center justify-between gap-2">
          <p
            className={cn(
              "truncate text-xs",
              hasUnread
                ? "font-medium text-foreground"
                : "text-muted-foreground",
            )}
          >
            {preview}
          </p>
          {hasUnread ? (
            <Badge variant="default" className="shrink-0">
              {unreadCount}
            </Badge>
          ) : null}
        </div>
      </div>
    </button>
  );
}
