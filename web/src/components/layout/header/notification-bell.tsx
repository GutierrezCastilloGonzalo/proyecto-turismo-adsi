"use client";

import { Bell } from "lucide-react";
import Link from "next/link";
import { useCallback, useEffect, useRef, useState } from "react";

import { NotificationItem } from "@/app/(dashboard)/notifications/_components/list/notification-item";
import {
  getBucketLabel,
  groupByTimeBucket,
  type TimeBucket,
} from "@/app/(dashboard)/notifications/_utils/time-buckets";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useHydrated } from "@/hooks/use-hydrated";
import { useMarkAsReadOnVisible } from "@/hooks/use-mark-as-read-on-visible";
import {
  useDeleteNotification,
  useMarkAllNotificationsAsRead,
  usePagedNotifications,
  useUnreadCount,
} from "@/hooks/use-notifications";
import { usePreserveScroll } from "@/hooks/use-preserve-scroll";
import { cn } from "@/lib/utils";

/** Campana: 12 por página + infinite scroll (no se queda en 10). */
const POPOVER_PAGE_SIZE = 12;
const BUCKETS: TimeBucket[] = ["today", "yesterday", "earlier"];

export function NotificationBell() {
  const { query, allItems, handleScrollEnd, isFetchingNextPage } =
    usePagedNotifications(POPOVER_PAGE_SIZE);
  const { data: unreadData } = useUnreadCount();
  const unreadCount = Number(unreadData?.count ?? 0);
  const markAllAsRead = useMarkAllNotificationsAsRead();
  const deleteNotification = useDeleteNotification();
  const { observe } = useMarkAsReadOnVisible();

  const scrollRef = useRef<HTMLDivElement>(null);
  const { saveSnapshot, isRestoringRef } = usePreserveScroll(
    scrollRef,
    allItems.length,
  );

  const hasUnread = unreadCount > 0;
  const [shakeKey, setShakeKey] = useState(0);
  const hasMounted = useHydrated();
  const prevCount = useRef(-1);

  useEffect(() => {
    if (unreadCount > 0 && unreadCount > prevCount.current) {
      setShakeKey((k) => k + 1);
    }
    prevCount.current = unreadCount;
  }, [unreadCount]);

  const onScrollEnd = useCallback(() => {
    if (isRestoringRef?.current || isFetchingNextPage) return;
    saveSnapshot?.();
    handleScrollEnd?.();
  }, [handleScrollEnd, saveSnapshot, isFetchingNextPage, isRestoringRef]);

  const unreadItems = allItems.filter((n) => !n.isRead);

  const renderList = (items: typeof allItems) => {
    if (items.length === 0) {
      return (
        <div className="p-8 text-center text-sm text-muted-foreground">
          Sin notificaciones
        </div>
      );
    }

    const grouped = groupByTimeBucket(items, (n) => n.createdAt);

    return (
      <>
        {BUCKETS.map((bucket) => {
          const group = grouped.get(bucket);
          if (!group || group.length === 0) return null;
          return (
            <div key={bucket}>
              <div className="flex items-center gap-2 px-4 pb-1 pt-2.5 text-[10.5px] font-semibold uppercase tracking-wider text-muted-foreground">
                {getBucketLabel(bucket)}
                <div className="h-px flex-1 bg-border" />
              </div>
              {group.map((n) => (
                <NotificationItem
                  key={n.id}
                  notification={n}
                  compact
                  observeRef={observe}
                  onDelete={(id) =>
                    deleteNotification.mutate({
                      params: { path: { id } },
                    })
                  }
                />
              ))}
            </div>
          );
        })}
      </>
    );
  };

  if (!hasMounted) {
    return (
      <div
        className="relative shrink-0 rounded-xl border border-border bg-card p-1.5 sm:p-2"
        aria-hidden
      >
        <Bell className="size-[18px]" />
      </div>
    );
  }

  return (
    <Popover>
      <PopoverTrigger
        className="relative shrink-0 cursor-pointer rounded-xl border border-border bg-card p-1.5 transition-colors hover:bg-accent sm:p-2"
        aria-label={
          hasUnread
            ? `Notificaciones, ${unreadCount} sin leer`
            : "Notificaciones"
        }
        data-testid="notification-bell"
      >
        <Bell
          key={shakeKey}
          className={cn("size-[18px]", shakeKey > 0 && "bell-shake-anim")}
        />
        {hasUnread ? (
          <span className="absolute -top-1.5 -right-1.5 flex min-w-[20px] items-center justify-center rounded-full bg-rose-500 px-1 py-0.5 font-semibold text-[10px] text-white leading-none ring-2 ring-background">
            {unreadCount > 99 ? "99+" : unreadCount}
          </span>
        ) : null}
      </PopoverTrigger>

      <PopoverContent
        align="end"
        className="w-[min(420px,calc(100vw-1.5rem))] p-0"
      >
        <div className="border-b px-4 pb-2.5 pt-3.5">
          <div className="mb-2.5 flex items-center justify-between">
            <div className="flex items-center gap-2">
              <span className="text-sm font-semibold">Notificaciones</span>
              {hasUnread ? (
                <span className="rounded-full bg-primary/10 px-2 py-0.5 font-mono text-[10.5px] font-medium text-primary">
                  {unreadCount} nueva{unreadCount !== 1 ? "s" : ""}
                </span>
              ) : null}
            </div>
            <button
              type="button"
              className={cn(
                "rounded-md border px-2 py-1 text-xs font-medium transition-colors hover:bg-accent",
                !hasUnread && "pointer-events-none opacity-45",
              )}
              onClick={() => markAllAsRead.mutate({})}
              disabled={!hasUnread}
            >
              Marcar todo leído
            </button>
          </div>

          <Tabs defaultValue="all">
            <TabsList className="h-auto gap-0.5 rounded-lg bg-muted/50 p-0.5">
              <TabsTrigger
                value="all"
                className="rounded-md px-2.5 py-1 text-xs"
              >
                Todas{" "}
                <span className="ml-1 font-mono text-muted-foreground">
                  {Number(query.data?.pages[0]?.total ?? allItems.length)}
                </span>
              </TabsTrigger>
              <TabsTrigger
                value="unread"
                className="rounded-md px-2.5 py-1 text-xs"
              >
                No leídas{" "}
                <span className="ml-1 font-mono text-muted-foreground">
                  {unreadCount}
                </span>
              </TabsTrigger>
            </TabsList>

            {query.isLoading ? (
              <div className="flex items-center justify-center p-8">
                <Spinner className="size-5" />
              </div>
            ) : null}

            {!query.isLoading ? (
              <>
                <TabsContent value="all" className="mt-0">
                  <div
                    ref={scrollRef}
                    onScroll={(e) => {
                      const el = e.currentTarget;
                      if (
                        el.scrollTop + el.clientHeight >=
                        el.scrollHeight - 4
                      ) {
                        onScrollEnd();
                      }
                    }}
                    className="max-h-96 overflow-y-auto"
                  >
                    {renderList(allItems)}
                    {isFetchingNextPage ? (
                      <div className="flex justify-center py-3">
                        <Spinner className="size-4" />
                      </div>
                    ) : null}
                  </div>
                </TabsContent>

                <TabsContent value="unread" className="mt-0">
                  <div className="max-h-96 overflow-y-auto">
                    {renderList(unreadItems)}
                  </div>
                </TabsContent>
              </>
            ) : null}
          </Tabs>
        </div>

        <div className="flex items-center justify-end border-t bg-muted/30 px-4 py-2.5">
          <Link
            href="/notifications"
            className="text-xs font-medium text-muted-foreground transition-colors hover:text-foreground"
          >
            Ver todas →
          </Link>
        </div>
      </PopoverContent>
    </Popover>
  );
}
