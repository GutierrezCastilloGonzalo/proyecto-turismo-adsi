"use client";

import { Filter } from "lucide-react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { useMarkAsReadOnVisible } from "@/hooks/use-mark-as-read-on-visible";
import {
  useDeleteNotification,
  useMarkAllNotificationsAsRead,
  useMarkNotificationsAsRead,
  useNotificationCategories,
  useNotificationCounts,
  usePagedNotifications,
} from "@/hooks/use-notifications";
import type { components } from "@/lib/api-types";
import { NotificationsList } from "../list/notifications-list";
import { NotificationsSidebar } from "../sidebar/notifications-sidebar";

type NotificationType = components["schemas"]["NotificationType"];
type NotificationPriority = components["schemas"]["NotificationPriority"];
type ViewFilter = "all" | "unread" | "mentions" | "approvals";

/** Página: 25 por request (máx API 100). Infinite scroll carga el resto. */
const PAGE_SIZE = 25;

export function NotificationsPageContent() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const currentView = (searchParams.get("view") as ViewFilter) || "all";
  const category = searchParams.get("category") ?? undefined;
  const priority =
    (searchParams.get("priority") as NotificationPriority) ?? undefined;
  const search = searchParams.get("search") ?? undefined;

  const [searchInput, setSearchInput] = useState(search ?? "");

  const setParam = useCallback(
    (key: string, value: string | undefined) => {
      const params = new URLSearchParams(searchParams.toString());
      if (value) params.set(key, value);
      else params.delete(key);
      router.replace(`${pathname}?${params.toString()}`, { scroll: false });
    },
    [pathname, router, searchParams],
  );

  const setParams = useCallback(
    (updates: Record<string, string | undefined>) => {
      const params = new URLSearchParams(searchParams.toString());
      for (const [key, value] of Object.entries(updates)) {
        if (value) params.set(key, value);
        else params.delete(key);
      }
      router.replace(`${pathname}?${params.toString()}`, { scroll: false });
    },
    [pathname, router, searchParams],
  );

  useEffect(() => {
    const t = setTimeout(
      () => setParam("search", searchInput || undefined),
      300,
    );
    return () => clearTimeout(t);
  }, [searchInput, setParam]); // eslint-disable-line react-hooks/exhaustive-deps

  const typeFilter: NotificationType | undefined =
    currentView === "mentions"
      ? "Mention"
      : currentView === "approvals"
        ? "Approval"
        : undefined;
  const isReadFilter = currentView === "unread" ? false : undefined;

  const { query, allItems, handleScrollEnd, isFetchingNextPage } =
    usePagedNotifications(PAGE_SIZE, {
      Category: category,
      Priority: priority,
      Type: typeFilter,
      IsRead: isReadFilter,
      Search: search,
    });

  const { data: rawCounts } = useNotificationCounts();
  const counts = {
    total: Number(rawCounts?.total ?? 0),
    unread: Number(rawCounts?.unread ?? 0),
    mentions: Number(rawCounts?.mentions ?? 0),
    approvals: Number(rawCounts?.approvals ?? 0),
  };
  const { data: categoriesData } = useNotificationCategories();
  const categories = Array.isArray(categoriesData) ? categoriesData : [];
  const deleteNotification = useDeleteNotification();
  const markAsRead = useMarkNotificationsAsRead();
  const markAllAsRead = useMarkAllNotificationsAsRead();
  const { observe } = useMarkAsReadOnVisible();
  const sentinelRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const el = sentinelRef.current;
    if (!el) return;
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting) handleScrollEnd();
      },
      { threshold: 0.1 },
    );
    observer.observe(el);
    return () => observer.disconnect();
  }, [handleScrollEnd]);

  const handleDelete = useCallback(
    (id: string) => deleteNotification.mutate({ params: { path: { id } } }),
    [deleteNotification],
  );

  const handleMarkAsRead = useCallback(
    (id: string) => markAsRead.mutate({ body: { notificationIds: [id] } }),
    [markAsRead],
  );

  const totalCount = Number(query.data?.pages[0]?.total ?? counts.total);

  return (
    <PageContainer
      pageTitle="Notificaciones"
      pageDescription="Reservas, check-in/out, cancelaciones y demás actividad del hotel."
      pageHeaderAction={
        <Button
          variant="outline"
          size="sm"
          onClick={() => markAllAsRead.mutate({})}
          disabled={counts.unread === 0}
        >
          Marcar todo leído
        </Button>
      }
    >
      <div className="flex flex-col items-start gap-5 md:grid md:grid-cols-[240px_1fr]">
        <div className="flex w-full items-center justify-between md:hidden">
          <Sheet>
            <SheetTrigger
              render={
                <Button
                  variant="outline"
                  size="sm"
                  className="flex items-center gap-2"
                />
              }
            >
              <Filter className="size-4" />
              Filtros y vistas
            </SheetTrigger>
            <SheetContent side="left" className="w-[min(88vw,320px)] p-0">
              <SheetHeader className="border-b p-4">
                <SheetTitle>Filtros</SheetTitle>
                <SheetDescription className="sr-only">
                  Filtra las notificaciones por vista, categoría o prioridad.
                </SheetDescription>
              </SheetHeader>
              <div className="max-h-[calc(100vh-70px)] overflow-y-auto px-2">
                <NotificationsSidebar
                  currentView={currentView}
                  category={category}
                  priority={priority}
                  counts={counts}
                  categories={categories}
                  setParam={setParam}
                  setParams={setParams}
                />
              </div>
            </SheetContent>
          </Sheet>
        </div>

        <div className="sticky top-20 hidden md:block">
          <NotificationsSidebar
            className="max-h-[calc(100vh-7rem)] overflow-y-auto"
            currentView={currentView}
            category={category}
            priority={priority}
            counts={counts}
            categories={categories}
            setParam={setParam}
            setParams={setParams}
          />
        </div>

        <NotificationsList
          searchInput={searchInput}
          setSearchInput={setSearchInput}
          allItems={allItems}
          totalCount={totalCount}
          isLoading={query.isLoading}
          isFetchingNextPage={isFetchingNextPage}
          handleDelete={handleDelete}
          handleMarkAsRead={handleMarkAsRead}
          observeRef={observe}
          sentinelRef={sentinelRef}
        />
      </div>
    </PageContainer>
  );
}
