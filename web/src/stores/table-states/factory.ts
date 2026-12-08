import type { SortingState, VisibilityState } from "@tanstack/react-table";
import { create } from "zustand";
import { createJSONStorage, persist } from "zustand/middleware";

// ─── Date-aware serialization ────────────────────────────────────────────────
// JSON nativo no preserva Date objects; los marcamos con { __date__: "iso" }.

const dateReplacer = (_key: string, value: unknown): unknown => {
  if (value instanceof Date) return { __date__: value.toISOString() };
  return value;
};

const dateReviver = (_key: string, value: unknown): unknown => {
  if (
    value !== null &&
    typeof value === "object" &&
    "__date__" in value &&
    typeof (value as Record<string, unknown>).__date__ === "string"
  ) {
    return new Date((value as Record<string, unknown>).__date__ as string);
  }
  return value;
};

// ─── Tipos ──────────────────────────────────────────────────────────────────

export interface TableStoreState<TFilters extends object> {
  page: number; // 1-based (igual que usePagination)
  size: number;
  filters: TFilters;
  search: string; // valor enviado a la API (debounced)
  sorting: SortingState;
  columnVisibility: VisibilityState;
  // acciones
  setPage: (page: number) => void;
  setSize: (size: number) => void;
  setPagination: (page: number, size: number) => void;
  resetPagination: () => void;
  updateFilter: <K extends keyof TFilters>(
    key: K,
    value: TFilters[K] | undefined,
  ) => void;
  updateFilters: (partial: Partial<TFilters>) => void;
  clearFilters: () => void;
  setSearch: (search: string) => void;
  setSorting: (sorting: SortingState) => void;
  setColumnVisibility: (columnVisibility: VisibilityState) => void;
  reset: () => void;
}

// ─── Factory ─────────────────────────────────────────────────────────────────

export function createTableStore<TFilters extends object>(
  key: string,
  defaultFilters: TFilters,
  defaultSize = 10,
) {
  type S = TableStoreState<TFilters>;

  const defaults = {
    page: 1,
    size: defaultSize,
    filters: defaultFilters,
    search: "",
    sorting: [] as SortingState,
    columnVisibility: {} as VisibilityState,
  };

  return create<S>()(
    persist(
      (set) => ({
        ...defaults,

        setPage: (page) => set({ page }),
        setSize: (size) => set({ size }),
        setPagination: (page, size) => set({ page, size }),
        // Solo vuelve a la página 1; el tamaño lo elige el usuario y se mantiene.
        // Para resetear también el tamaño usar reset().
        resetPagination: () => set({ page: 1 }),

        updateFilter: (filterKey, value) =>
          set((state) => {
            const next = { ...state.filters };
            if (
              value === undefined ||
              value === null ||
              (value as unknown) === ""
            ) {
              delete next[filterKey];
            } else {
              next[filterKey] = value as TFilters[typeof filterKey];
            }
            return { filters: next, page: 1 };
          }),

        updateFilters: (partial) =>
          set((state) => {
            const next = { ...state.filters } as TFilters;
            for (const [k, v] of Object.entries(partial)) {
              if (v === undefined || v === null || v === "") {
                delete (next as Record<string, unknown>)[k];
              } else {
                (next as Record<string, unknown>)[k] = v;
              }
            }
            return { filters: next, page: 1 };
          }),

        clearFilters: () => set({ filters: defaultFilters }),

        setSearch: (search) => set({ search }),
        setSorting: (sorting) => set({ sorting }),
        setColumnVisibility: (columnVisibility) => set({ columnVisibility }),

        reset: () => set({ ...defaults }),
      }),
      {
        name: `table-state:${key}`,
        storage: createJSONStorage(() => sessionStorage, {
          replacer: dateReplacer,
          reviver: dateReviver,
        }),
        // Solo persistir datos; las acciones se reconstruyen en cada montaje
        partialize: (state): S =>
          ({
            page: state.page,
            size: state.size,
            filters: state.filters,
            search: state.search,
            sorting: state.sorting,
            columnVisibility: state.columnVisibility,
          }) as S,
      },
    ),
  );
}
