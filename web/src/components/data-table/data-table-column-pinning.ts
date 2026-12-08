import type { Column } from "@tanstack/react-table";
import type { CSSProperties } from "react";
import { cn } from "@/lib/utils";

export function getColumnPinningStyle<TData>(
  column: Column<TData>,
): CSSProperties {
  const isPinned = column.getIsPinned();
  if (!isPinned) return {};

  const isLastLeftPinned =
    isPinned === "left" && column.getIsLastColumn("left");
  const isFirstRightPinned =
    isPinned === "right" && column.getIsFirstColumn("right");

  return {
    boxShadow: isLastLeftPinned
      ? "-4px 0 4px -4px var(--border) inset"
      : isFirstRightPinned
        ? "4px 0 4px -4px var(--border) inset"
        : undefined,
    left: isPinned === "left" ? `${column.getStart("left")}px` : undefined,
    right: isPinned === "right" ? `${column.getAfter("right")}px` : undefined,
    position: "sticky",
    width: column.getSize(),
    minWidth: column.getSize(),
    zIndex: isPinned === "right" ? 2 : 1,
  };
}

export function getColumnPinningClassName<TData>(
  column: Column<TData>,
  variant: "head" | "cell",
): string {
  const isPinned = column.getIsPinned();
  if (!isPinned) return "";

  return cn(
    "bg-card",
    variant === "cell" &&
      "group-hover:bg-muted/50 group-data-[state=selected]:bg-muted",
    variant === "head" && "z-10",
  );
}
