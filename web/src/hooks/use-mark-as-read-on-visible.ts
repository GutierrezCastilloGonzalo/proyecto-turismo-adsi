"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useEffect, useRef } from "react";

import { fetchClient } from "@/lib/api";

const DEBOUNCE_MS = 800;

/**
 * Marca como leídas las notificaciones visibles (IntersectionObserver),
 * con update optimista del cache para no perder el scroll.
 */
export function useMarkAsReadOnVisible() {
  const queryClient = useQueryClient();
  const pendingIds = useRef(new Set<string>());
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const observerRef = useRef<IntersectionObserver | null>(null);

  const flush = useCallback(() => {
    if (pendingIds.current.size === 0) return;
    const ids = Array.from(pendingIds.current);
    pendingIds.current.clear();

    queryClient.setQueriesData(
      { queryKey: ["get", "/api/notifications/me"], exact: false },
      (old: unknown) => {
        if (!old || typeof old !== "object" || !("pages" in old)) return old;
        const data = old as {
          pages: Array<{ items?: Array<{ id: string; isRead: boolean }> }>;
        };
        return {
          ...data,
          pages: data.pages.map((page) => ({
            ...page,
            items: page.items?.map((item) =>
              ids.includes(item.id) ? { ...item, isRead: true } : item,
            ),
          })),
        };
      },
    );

    queryClient.setQueriesData(
      { queryKey: ["get", "/api/notifications/unread-count"], exact: false },
      (old: unknown) => {
        if (!old || typeof old !== "object" || !("count" in old)) return old;
        const data = old as { count: number | string };
        return {
          ...data,
          count: Math.max(0, Number(data.count) - ids.length),
        };
      },
    );

    void fetchClient.PATCH("/api/notifications/mark-as-read", {
      body: { notificationIds: ids },
    });
  }, [queryClient]);

  useEffect(() => {
    observerRef.current = new IntersectionObserver(
      (entries) => {
        let changed = false;
        for (const entry of entries) {
          if (entry.isIntersecting) {
            const id = (entry.target as HTMLElement).dataset.notificationId;
            if (id) {
              pendingIds.current.add(id);
              changed = true;
            }
            observerRef.current?.unobserve(entry.target);
          }
        }
        if (changed) {
          if (timerRef.current) clearTimeout(timerRef.current);
          timerRef.current = setTimeout(flush, DEBOUNCE_MS);
        }
      },
      { threshold: 0.5 },
    );

    return () => {
      observerRef.current?.disconnect();
      if (timerRef.current) {
        clearTimeout(timerRef.current);
        flush();
      }
    };
  }, [flush]);

  const observe = useCallback((id: string, el: HTMLElement | null) => {
    if (!el || !observerRef.current) return;
    el.dataset.notificationId = id;
    observerRef.current.observe(el);
  }, []);

  return { observe };
}
