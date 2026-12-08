import type { VisibilityState } from "@tanstack/react-table";
import { useCallback } from "react";

export type ColumnVisibilityStoreSlice = {
  columnVisibility: VisibilityState;
  setColumnVisibility: (columnVisibility: VisibilityState) => void;
};

export function useTableColumnVisibility({
  columnVisibility,
  setColumnVisibility,
}: ColumnVisibilityStoreSlice) {
  const onColumnVisibilityChange = useCallback(
    (next: VisibilityState) => setColumnVisibility(next),
    [setColumnVisibility],
  );

  return { columnVisibility, onColumnVisibilityChange };
}
