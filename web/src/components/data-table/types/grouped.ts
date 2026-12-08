/**
 * Column definition for grouped mode.
 * Each column renders a cell per flattened row within a group.
 */
// biome-ignore lint: TRow defaults to any so consumers aren't forced to specify a generic when the cell renderer already knows the type.
export interface GroupedColumnDef<TRow = any> {
  id: string;
  header: string | React.ReactNode;
  cell: (row: TRow) => React.ReactNode;
  className?: string;
  headerClassName?: string;
  /**
   * Clases en el `<col>` asociado (modo agrupado con `table-fixed`).
   * Útil para fijar ancho de columnas y evitar que una sola absorba el espacio.
   */
  colClassName?: string;
}

/** Posición de una fila plana dentro de la tabla agrupada. */
export type GroupedRowSelection = {
  groupIndex: number;
  rowIndex: number;
};

/**
 * Contexto al hacer clic en una fila del modo agrupado.
 * Usar con `TableWithSidePanel` en lugar del panel inferior integrado.
 */
export type GroupedRowClickContext<
  // biome-ignore lint/suspicious/noExplicitAny: defaults so consumers aren't forced to specify generics
  TData = any,
  // biome-ignore lint/suspicious/noExplicitAny: defaults so consumers aren't forced to specify generics
  TRow = any,
> = DetailPanelContext<TData, TRow>;

// ── Detail panel (expandable sub-view below the grouped table) ─────────────

/**
 * Context passed to the detail panel render function.
 * TData = the top-level group item (e.g. CourseAssignmentGroupedDto).
 * TRow  = the flattened row type (e.g. FlatRow).
 */
// biome-ignore lint: TData and TRow default to any so consumers aren't forced to specify generics.
export interface DetailPanelContext<TData = any, TRow = any> {
  /** The top-level group item (e.g. the teacher group object). */
  group: TData;
  /** The specific flat row that was clicked. */
  row: TRow;
  /** Index of the group in the data array. */
  groupIndex: number;
  /** Index of the row within the group's flat rows. */
  rowIndex: number;
  /** Callback to close/collapse the detail panel. */
  onClose: () => void;
}

/**
 * Configuration for the resizable detail panel in grouped mode.
 * When provided, las filas son clicables y se abre el detalle (`placement`).
 * Con detalle abierto: en `right` se monta el grupo resizable; en `bottom` se apila
 * sin resizable. Sin selección la tabla conserva altura natural.
 */
// biome-ignore lint: TData and TRow default to any so consumers aren't forced to specify generics.
export interface GroupedDetailPanelConfig<TData = any, TRow = any> {
  /** Render the detail panel content. */
  renderDetailContent: (
    context: DetailPanelContext<TData, TRow>,
  ) => React.ReactNode;
  /**
   * Tamaños en % del panel de detalle. Solo aplican con `placement: "right"`
   * (split horizontal con `react-resizable-panels`).
   */
  /** @default 40 */
  defaultSize?: number;
  /** @default 20 */
  minSize?: number;
  /** @default 70 */
  maxSize?: number;
  /** Si se muestra el grip del separador. Solo aplica con `placement: "right"`. @default true */
  showHandle?: boolean;
  /**
   * Dónde se abre el panel de detalle respecto a la tabla.
   * - `"bottom"` (por defecto): tabla arriba y detalle debajo **apilados**; el detalle
   *   hace scroll dentro de una caja con altura máxima (sin resize raro en vertical).
   * - `"right"`: tabla a la izquierda y detalle a la derecha, **con resize horizontal**.
   */
  placement?: "bottom" | "right";
}
