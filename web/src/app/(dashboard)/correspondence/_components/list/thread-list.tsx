"use client";

import { MailPlusIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";

import type { ThreadListItem } from "../../_types/correspondence.types";
import { ThreadListItemRow } from "./thread-list-item";

type Props = {
  threads: ThreadListItem[];
  activeThreadId: string | undefined;
  isLoading: boolean;
  isError: boolean;
  hasNextPage: boolean;
  isFetchingNextPage: boolean;
  onLoadMore: () => void;
  onSelect: (id: string) => void;
  onNewThread: () => void;
};

export function ThreadList({
  threads,
  activeThreadId,
  isLoading,
  isError,
  hasNextPage,
  isFetchingNextPage,
  onLoadMore,
  onSelect,
  onNewThread,
}: Props) {
  return (
    <div className="flex h-full min-h-0 min-w-0 flex-col rounded-xl border bg-card">
      <div className="flex shrink-0 items-center justify-between gap-2 border-b px-3 py-3">
        <h2 className="text-sm font-semibold">Conversaciones</h2>
        <Button variant="outline" size="sm" onClick={onNewThread}>
          <MailPlusIcon />
          Nueva
        </Button>
      </div>

      <div className="flex-1 space-y-1 overflow-y-auto p-2">
        {isLoading ? (
          <div className="space-y-2 p-1">
            <Skeleton className="h-14 w-full" />
            <Skeleton className="h-14 w-full" />
            <Skeleton className="h-14 w-full" />
          </div>
        ) : isError ? (
          <p className="p-3 text-sm text-muted-foreground">
            No se pudieron cargar las conversaciones.
          </p>
        ) : threads.length === 0 ? (
          <p className="p-3 text-sm text-muted-foreground">
            Todavía no tienes conversaciones. Inicia una con &quot;Nueva&quot;.
          </p>
        ) : (
          <>
            {threads.map((thread) => (
              <ThreadListItemRow
                key={thread.id}
                thread={thread}
                isActive={thread.id === activeThreadId}
                onClick={() => onSelect(thread.id)}
              />
            ))}
            {hasNextPage ? (
              <Button
                variant="ghost"
                size="sm"
                className="w-full text-muted-foreground"
                disabled={isFetchingNextPage}
                onClick={onLoadMore}
              >
                {isFetchingNextPage ? "Cargando…" : "Cargar más"}
              </Button>
            ) : null}
          </>
        )}
      </div>
    </div>
  );
}
