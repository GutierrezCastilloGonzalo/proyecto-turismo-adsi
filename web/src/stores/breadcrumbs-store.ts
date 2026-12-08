import { create } from "zustand";

export type BreadcrumbOverride = {
  /** Pattern de la ruta (ej: `/users/roles/[roleId]`) */
  pattern: string;
  /** Label para reemplazar */
  label: string;
  type:
    | "replace-segment"
    | "replace-all"
    | "replace-from-segment"
    | "remove-segment";
  /** Índice del segmento a reemplazar/quitar (0 = primer segmento de la URL, sin Inicio) */
  segmentIndex?: number;
  /** Desde qué segmento reemplazar el resto (replace-from-segment) */
  fromSegmentIndex?: number;
  /** Quita el url del segmento (no clickeable) */
  removeUrl?: boolean;
  /** URL personalizada para el segmento (replace-segment) */
  url?: string;
  /**
   * Migas extra después del label (replace-from-segment): para fichas con
   * pestañas en la URL, ej. Tour › Precios › Tarifario. La última es la actual;
   * el label del segmento pasa a ser un enlace al `url` indicado.
   */
  append?: { title: string; url?: string }[];
};

type BreadcrumbState = {
  overrides: BreadcrumbOverride[];
  setOverride: (override: BreadcrumbOverride) => void;
  removeOverride: (override: BreadcrumbOverride) => void;
  clearOverride: (pattern: string) => void;
  clearAllOverrides: () => void;
};

export const useBreadcrumbStore = create<BreadcrumbState>((set) => ({
  overrides: [],
  setOverride: (override) =>
    set((state) => {
      // Clave única: pattern + type + segmentIndex + fromSegmentIndex
      const filtered = state.overrides.filter(
        (o) =>
          !(
            o.pattern === override.pattern &&
            o.type === override.type &&
            o.segmentIndex === override.segmentIndex &&
            o.fromSegmentIndex === override.fromSegmentIndex
          ),
      );
      return { overrides: [...filtered, override] };
    }),
  removeOverride: (override) =>
    set((state) => ({
      overrides: state.overrides.filter(
        (o) =>
          !(
            o.pattern === override.pattern &&
            o.type === override.type &&
            o.segmentIndex === override.segmentIndex &&
            o.fromSegmentIndex === override.fromSegmentIndex
          ),
      ),
    })),
  clearOverride: (pattern) =>
    set((state) => ({
      overrides: state.overrides.filter((o) => o.pattern !== pattern),
    })),
  clearAllOverrides: () => set({ overrides: [] }),
}));
