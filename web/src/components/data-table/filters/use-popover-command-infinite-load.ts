"use client";

import * as React from "react";

/**
 * Infinite scroll dentro de Popover + cmdk: observa un sentinel al final del
 * `CommandList` usando ese nodo como `root` (evita depender del burbujeo de
 * `scroll` y de que el ref coincida con el nodo que realmente hace overflow).
 */
export function usePopoverCommandInfiniteLoad({
  open,
  hasNextPage,
  isLoadingMore,
  onLoadMore,
  scrollRootRef,
  sentinelRef,
  /** P. ej. `options.length` para re-evaluar tras nuevas filas */
  contentVersion,
}: {
  open: boolean;
  hasNextPage: boolean;
  isLoadingMore: boolean;
  onLoadMore?: () => void;
  scrollRootRef: React.RefObject<HTMLDivElement | null>;
  sentinelRef: React.RefObject<HTMLDivElement | null>;
  contentVersion: number;
}) {
  React.useEffect(() => {
    if (!open || !onLoadMore || !hasNextPage || isLoadingMore) return;

    let cancelled = false;
    let observer: IntersectionObserver | null = null;

    const timer = window.setTimeout(() => {
      if (cancelled) return;
      const root = scrollRootRef.current;
      const sentinel = sentinelRef.current;
      if (!root || !sentinel) return;

      observer = new IntersectionObserver(
        (entries) => {
          if (cancelled) return;
          if (entries[0]?.isIntersecting) {
            onLoadMore();
          }
        },
        { root, rootMargin: "0px 0px 160px 0px", threshold: 0 },
      );
      observer.observe(sentinel);
    }, 0);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
      observer?.disconnect();
    };
  }, [
    open,
    hasNextPage,
    isLoadingMore,
    onLoadMore,
    contentVersion,
    scrollRootRef,
    sentinelRef,
  ]);
}
