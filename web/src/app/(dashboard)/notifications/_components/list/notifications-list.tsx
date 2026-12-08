"use client";

import { Inbox, Search } from "lucide-react";

import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import type { components } from "@/lib/api-types";
import { getBucketLabel, groupByTimeBucket } from "../../_utils/time-buckets";
import { NotificationItem } from "./notification-item";

type Notification = components["schemas"]["NotificationResponse"];

interface NotificationsListProps {
  searchInput: string;
  setSearchInput: (val: string) => void;
  allItems: Notification[];
  totalCount?: number;
  isLoading: boolean;
  isFetchingNextPage: boolean;
  handleDelete: (id: string) => void;
  handleMarkAsRead: (id: string) => void;
  observeRef?: (id: string, el: HTMLElement | null) => void;
  sentinelRef: React.RefObject<HTMLDivElement | null>;
}

const BUCKETS = ["today", "yesterday", "earlier"] as const;

export function NotificationsList({
  searchInput,
  setSearchInput,
  allItems,
  totalCount,
  isLoading,
  isFetchingNextPage,
  handleDelete,
  handleMarkAsRead,
  observeRef,
  sentinelRef,
}: NotificationsListProps) {
  const grouped = groupByTimeBucket(allItems, (n) => n.createdAt);
  const shown = allItems.length;
  const total = totalCount ?? shown;

  return (
    <section className="overflow-hidden rounded-xl border bg-card">
      <div className="flex flex-col gap-3 border-b px-4 py-3 sm:flex-row sm:items-center">
        <div className="relative w-full sm:max-w-sm sm:flex-1">
          <Search
            size={14}
            className="absolute left-2.5 top-1/2 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            placeholder="Buscar notificaciones..."
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            className="h-8 w-full pl-8 text-sm"
          />
        </div>
        <span className="font-mono text-xs text-muted-foreground sm:ml-auto">
          {shown}
          {total > shown ? ` de ${total}` : ""} resultado
          {shown !== 1 ? "s" : ""}
        </span>
      </div>

      {isLoading ? (
        <div className="flex items-center justify-center py-16">
          <Spinner className="size-6" />
        </div>
      ) : null}

      {!isLoading && allItems.length === 0 ? (
        <div className="px-6 py-20 text-center">
          <div className="mx-auto mb-3 flex size-11 items-center justify-center rounded-xl border bg-muted">
            <Inbox size={18} className="text-muted-foreground" />
          </div>
          <p className="text-sm font-semibold">Todo al día</p>
          <p className="mt-1 text-xs text-muted-foreground">
            No tienes notificaciones con estos filtros.
          </p>
        </div>
      ) : null}

      {!isLoading && allItems.length > 0 ? (
        <div>
          {BUCKETS.map((bucket) => {
            const group = grouped.get(bucket);
            if (!group || group.length === 0) return null;
            return (
              <div key={bucket}>
                <div className="flex items-center gap-2 bg-muted/30 px-4 pb-1.5 pt-2.5 text-[10.5px] font-semibold uppercase tracking-wider text-muted-foreground">
                  {getBucketLabel(bucket)}
                  <span className="font-mono font-normal">{group.length}</span>
                  <div className="h-px flex-1 bg-border" />
                </div>
                {group.map((n) => (
                  <NotificationItem
                    key={n.id}
                    notification={n}
                    onDelete={handleDelete}
                    onToggleRead={!n.isRead ? handleMarkAsRead : undefined}
                    observeRef={observeRef}
                  />
                ))}
              </div>
            );
          })}

          <div ref={sentinelRef} className="h-1" />

          {isFetchingNextPage ? (
            <div className="flex justify-center py-4">
              <Spinner className="size-5" />
            </div>
          ) : null}
        </div>
      ) : null}
    </section>
  );
}
