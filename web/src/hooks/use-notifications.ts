"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useRef } from "react";

import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

type NotificationFilters = {
  Category?: string;
  Priority?: components["schemas"]["NotificationPriority"];
  Type?: components["schemas"]["NotificationType"];
  IsRead?: boolean;
  Search?: string;
};

function notificationPredicate(query: {
  queryKey: readonly unknown[];
}): boolean {
  const key = query.queryKey;
  return key.some(
    (part) => typeof part === "string" && part.includes("/api/notifications"),
  );
}

/** Campana: 15 por página con infinite scroll. Página: 25 (máx API 100). */
export function usePagedNotifications(
  pageSize = 25,
  filters?: NotificationFilters,
) {
  const query = backend.useInfiniteQuery(
    "get",
    "/api/notifications/me",
    {
      params: {
        query: { Page: 1, PageSize: pageSize, ...filters },
      },
    },
    {
      getNextPageParam: (lastPage) => {
        if (!lastPage?.hasNext) return undefined;
        return Number(lastPage.page ?? 1) + 1;
      },
      initialPageParam: 1,
      pageParamName: "Page",
    },
  );

  const allItems = query.data?.pages.flatMap((page) => page?.items ?? []) ?? [];

  const hasNextPageRef = useRef(false);
  const isFetchingNextPageRef = useRef(false);
  hasNextPageRef.current = Boolean(query.hasNextPage);
  isFetchingNextPageRef.current = query.isFetchingNextPage;

  const handleScrollEnd = useCallback(() => {
    if (hasNextPageRef.current && !isFetchingNextPageRef.current) {
      void query.fetchNextPage();
    }
  }, [query.fetchNextPage]);

  return {
    query,
    allItems,
    handleScrollEnd,
    isFetchingNextPage: query.isFetchingNextPage,
  };
}

export function useUnreadCount() {
  return backend.useQuery("get", "/api/notifications/unread-count", {});
}

export function useMarkNotificationsAsRead() {
  const queryClient = useQueryClient();
  return backend.useMutation("patch", "/api/notifications/mark-as-read", {
    onSuccess: () =>
      queryClient.invalidateQueries({ predicate: notificationPredicate }),
  });
}

export function useMarkAllNotificationsAsRead() {
  const queryClient = useQueryClient();
  return backend.useMutation("patch", "/api/notifications/mark-all-as-read", {
    onSuccess: () =>
      queryClient.invalidateQueries({ predicate: notificationPredicate }),
  });
}

export function useDeleteNotification() {
  const queryClient = useQueryClient();
  return backend.useMutation("delete", "/api/notifications/{id}", {
    onSuccess: () =>
      queryClient.invalidateQueries({ predicate: notificationPredicate }),
  });
}

export function useNotificationCategories() {
  return backend.useQuery("get", "/api/notifications/categories", {});
}

export function useNotificationCounts() {
  return backend.useQuery("get", "/api/notifications/counts", {});
}

export function useInvalidateNotifications() {
  const queryClient = useQueryClient();
  return useCallback(
    () => queryClient.invalidateQueries({ predicate: notificationPredicate }),
    [queryClient],
  );
}
