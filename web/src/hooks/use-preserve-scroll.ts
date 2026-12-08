"use client";

import type { RefObject } from "react";
import { useLayoutEffect, useRef } from "react";

/**
 * Preserva scroll al appendear páginas (infinite scroll).
 */
export function usePreserveScroll(
  ref: RefObject<HTMLElement | null>,
  _itemCount: number,
) {
  const snapshotRef = useRef<{
    scrollTop: number;
    scrollHeight: number;
  } | null>(null);
  const isRestoringRef = useRef(false);

  const saveSnapshot = () => {
    const el = ref.current;
    if (!el) return;
    snapshotRef.current = {
      scrollTop: el.scrollTop,
      scrollHeight: el.scrollHeight,
    };
  };

  useLayoutEffect(() => {
    const el = ref.current;
    const snap = snapshotRef.current;
    if (!el || !snap) return;

    if (snap.scrollTop > 0) {
      isRestoringRef.current = true;
      requestAnimationFrame(() => {
        requestAnimationFrame(() => {
          const newHeight = el.scrollHeight;
          el.scrollTop = snap.scrollTop + (newHeight - snap.scrollHeight);
          snapshotRef.current = null;
          setTimeout(() => {
            isRestoringRef.current = false;
          }, 120);
        });
      });
    } else {
      snapshotRef.current = null;
    }
  }, [ref]);

  return { saveSnapshot, isRestoringRef };
}
