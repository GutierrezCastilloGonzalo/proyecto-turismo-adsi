"use client";
import {
  type ColumnDef,
  type ColumnFiltersState,
  type ColumnPinningState,
  type ExpandedState,
  type FilterFn,
  flexRender,
  getCoreRowModel,
  getFacetedRowModel,
  getFacetedUniqueValues,
  getFilteredRowModel,
  getPaginationRowModel,
  getSortedRowModel,
  type PaginationState,
  type Row,
  type SortingState,
  type Table as TableInstance,
  type Updater,
  useReactTable,
  type VisibilityState,
} from "@tanstack/react-table";
import { FileQuestion } from "lucide-react";
import * as React from "react";
import type { PanelImperativeHandle } from "react-resizable-panels";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import {
  ResizableHandle,
  ResizablePanel,
  ResizablePanelGroup,
} from "@/components/ui/resizable";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useMediaQuery } from "@/hooks/use-media-query";
import { cn } from "@/lib/utils";
import { DataTableBulkActionsToolbar } from "./data-table-bulk-actions";
import {
  getColumnPinningClassName,
  getColumnPinningStyle,
} from "./data-table-column-pinning";
import { DataTablePagination } from "./data-table-pagination";
import { DataTableToolbar } from "./data-table-toolbar";
import type { ServerPaginationTanstackTableConfig } from "./types/custom-pagination";
import type { FacetedFilter } from "./types/faceted-filters";
import type {
  GroupedColumnDef,
  GroupedDetailPanelConfig,
  GroupedRowClickContext,
  GroupedRowSelection,
} from "./types/grouped";

// Función de filtrado global correcta para TanStack Table v8
// biome-ignore lint: Needs to be generic to work with any table data type
const globalFilterFn: FilterFn<any> = (row, columnId, value) => {
  // biome-ignore lint: Needs to be generic to work with any table data type
  const getValue = (row: Row<any>) => {
    // Accede a los valores originales de la fila
    const rowValue =
      columnId === "_all"
        ? Object.values(row.original).join(" ")
        : row.getValue(columnId);

    // Convierte a string para la comparación
    return typeof rowValue === "string"
      ? rowValue.toLowerCase()
      : String(rowValue).toLowerCase();
  };

  const searchValue = value.toLowerCase();
  return getValue(row).includes(searchValue);
};

interface DataTableProps<TData, TValue> {
  className?: string;
  toolbarVisible?: boolean;
  columns: ColumnDef<TData, TValue>[];
  data: TData[];
  toolbarActions?:
    | React.ReactNode
    | ((table: TableInstance<TData>) => React.ReactNode);
  toolbarFooter?: React.ReactNode;
  /** Contenido de la barra flotante al seleccionar filas (botones, menús). Requiere columna de checkboxes (se añade sola si usas esta prop). */
  bulkActions?:
    | React.ReactNode
    | ((table: TableInstance<TData>) => React.ReactNode);
  /** Etiqueta singular para accesibilidad y el texto "N selected" (p. ej. "postulante"). */
  bulkActionsEntityName?: string;
  filterPlaceholder?: string;
  facetedFilters?: FacetedFilter<TValue>[];
  filterGroupContent?: React.ReactNode;
  onClearAll?: () => void;
  hasActiveFilters?: boolean;
  // Nuevas props para paginación del servidor
  serverPagination?: ServerPaginationTanstackTableConfig;
  getRowCanExpand?: (row: Row<TData>) => boolean;
  getSubRows?:
    | ((originalRow: TData, index: number) => TData[] | undefined)
    | undefined;
  renderExpandedRow?: (row: TData) => React.ReactNode;
  expandOnRowClick?: boolean;
  onClickRow?: (row: TData, event?: React.MouseEvent) => void;
  initialColumnVisibility?: VisibilityState;
  /** Visibilidad controlada externamente (p. ej. store de tabla). Se fusiona con `initialColumnVisibility`. */
  columnVisibility?: VisibilityState;
  onColumnVisibilityChange?: (visibility: VisibilityState) => void;
  /** Columnas fijas al hacer scroll horizontal (p. ej. `{ right: ["actions"] }`). */
  initialColumnPinning?: ColumnPinningState;
  // Props para manejar filtros externos
  externalGlobalFilter?: string;
  onGlobalFilterChange?: (value: string) => void;
  // biome-ignore lint: Needs to be generic to work with any table data type
  onFacetedFilterChange?: (columnId: string, value: any) => void;
  updatedColumnVisibilityConfig?: VisibilityState;
  // Prop para manejar loading interno
  isLoading?: boolean;
  loadingRowsCount?: number;
  // Prop para mostrar valor en input sin filtrar (server-side filtering)
  externalFilterValue?: string;
  // Props para tachar filas completas
  strikethroughField?: keyof TData;
  // biome-ignore lint: Needs to be generic to work with any table data type
  strikethroughValue?: any;
  strikethroughCondition?: (row: TData) => boolean;
  activeRowCondition?: (row: TData) => boolean;
  lockedRowCondition?: (row: TData) => boolean;

  // ─── Grouped mode ────────────────────────────────────────────────────
  /** Rendering mode. "default" renders the standard TanStack table, "grouped" renders a row-spanning grouped layout. */
  mode?: "default" | "grouped";
  /** (grouped) Extract the flat rows from each group in `data`. */
  // biome-ignore lint: Row type is opaque — the consumer's groupColumns cell renderers know the concrete type.
  getGroupRows?: (group: TData) => any[];
  /** (grouped) Header text for the group spanning column. */
  groupHeader?: string | React.ReactNode;
  /** (grouped) Render the spanning cell for each group. Receives the group item, how many rows it spans, whether it is collapsed, and a toggle callback. */
  renderGroupCell?: (
    group: TData,
    rowCount: number,
    isCollapsed: boolean,
    onToggle: () => void,
  ) => React.ReactNode;
  /** (grouped) Column definitions for each row inside a group. */
  groupColumns?: GroupedColumnDef[];
  /** (grouped) Extra className applied to the group spanning cell and its header. */
  groupCellClassName?: string;
  /** (grouped) Number of fake groups to render while loading. @default 3 */
  loadingGroupsCount?: number;
  /** (grouped) Number of fake rows per group while loading. @default 2 */
  loadingRowsPerGroup?: number;
  /** (grouped) Resizable detail panel config. When provided, rows become clickable and expand a detail panel below the table. */
  detailPanel?: GroupedDetailPanelConfig<TData>;
  /**
   * (grouped) Selección controlada por el padre (p. ej. `TableWithSidePanel`).
   * Preferir esto frente a `detailPanel` para el panel lateral.
   */
  groupedRowSelection?: GroupedRowSelection | null;
  /** (grouped) Clic en una fila plana; el padre decide toggle y qué mostrar en el side panel. */
  onGroupedRowClick?: (context: GroupedRowClickContext<TData>) => void;
}

export function DataTable<TData, TValue>({
  className,
  toolbarVisible = true,
  columns,
  data,
  toolbarActions,
  toolbarFooter,
  bulkActions,
  bulkActionsEntityName = "row",
  filterPlaceholder,
  facetedFilters,
  filterGroupContent,
  onClearAll,
  hasActiveFilters,
  serverPagination,
  getRowCanExpand,
  getSubRows,
  renderExpandedRow,
  expandOnRowClick,
  onClickRow,
  initialColumnVisibility,
  columnVisibility: externalColumnVisibility,
  onColumnVisibilityChange,
  initialColumnPinning,
  externalGlobalFilter,
  onGlobalFilterChange,
  onFacetedFilterChange,
  updatedColumnVisibilityConfig,
  isLoading = false,
  loadingRowsCount = 5,
  externalFilterValue,
  strikethroughField,
  strikethroughValue,
  strikethroughCondition,
  activeRowCondition,
  lockedRowCondition,
  // Grouped mode
  mode = "default",
  getGroupRows,
  groupHeader,
  renderGroupCell,
  groupColumns,
  groupCellClassName,
  loadingGroupsCount = 3,
  loadingRowsPerGroup = 2,
  detailPanel,
  groupedRowSelection,
  onGroupedRowClick,
}: DataTableProps<TData, TValue>) {
  const isGrouped = mode === "grouped";
  const groupedRowsAreInteractive = Boolean(detailPanel || onGroupedRowClick);

  // ─── Detail panel state (grouped mode, panel inferior integrado) ───────
  const [selectedDetail, setSelectedDetail] =
    React.useState<GroupedRowSelection | null>(null);
  const detailPanelRef = React.useRef<PanelImperativeHandle>(null);

  // ─── Collapsed groups state (grouped mode) ─────────────────────────────
  const [collapsedGroups, setCollapsedGroups] = React.useState<Set<number>>(
    new Set(),
  );

  const toggleGroupCollapsed = React.useCallback((gi: number) => {
    setCollapsedGroups((prev) => {
      const next = new Set(prev);
      if (next.has(gi)) {
        next.delete(gi);
      } else {
        next.add(gi);
        // Deselect any row from this group when collapsing
        setSelectedDetail((sel) => (sel?.groupIndex === gi ? null : sel));
      }
      return next;
    });
  }, []);

  // Reset selection when data changes (pagination, filters, etc.)
  React.useEffect(() => {
    setSelectedDetail(null);
    if (isGrouped && detailPanel) {
      detailPanelRef.current?.collapse();
    }
  }, [detailPanel, isGrouped]);

  const handleGroupedRowClick = React.useCallback(
    (gi: number, ri: number) => {
      if (onGroupedRowClick && getGroupRows) {
        const group = data[gi];
        if (!group) return;
        const rows = getGroupRows(group);
        const row = rows[ri];
        if (row === undefined) return;

        onGroupedRowClick({
          group,
          row,
          groupIndex: gi,
          rowIndex: ri,
          onClose: () => {},
        });
        return;
      }

      if (!detailPanel) return;

      setSelectedDetail((prev) => {
        const isSame = prev?.groupIndex === gi && prev?.rowIndex === ri;
        if (isSame) {
          detailPanelRef.current?.collapse();
          return null;
        }
        return { groupIndex: gi, rowIndex: ri };
      });
    },
    [detailPanel, onGroupedRowClick, getGroupRows, data],
  );

  /**
   * Tras el commit, expandimos el panel al `defaultSize` (porcentaje) solo en
   * `placement: "right"`. En `bottom` no hay split resizable.
   */
  React.useLayoutEffect(() => {
    if (!isGrouped || !detailPanel || !selectedDetail) return;
    if ((detailPanel.placement ?? "bottom") !== "right") return;
    const panel = detailPanelRef.current;
    if (!panel) return;

    const pct = Number(detailPanel.defaultSize ?? 40);
    const arg = `${pct}%`;

    try {
      if (panel.isCollapsed()) panel.expand();
      panel.resize(arg);
    } catch (err) {
      console.error("[DataTable grouped] resize() error", err);
    }
  }, [detailPanel, isGrouped, selectedDetail]);

  const renderDetailPanel = React.useCallback(() => {
    if (!selectedDetail || !detailPanel || !getGroupRows) return null;
    const group = data[selectedDetail.groupIndex];
    if (!group) return null;
    const rows = getGroupRows(group);
    const row = rows[selectedDetail.rowIndex];
    if (!row) return null;

    return detailPanel.renderDetailContent({
      group,
      row,
      groupIndex: selectedDetail.groupIndex,
      rowIndex: selectedDetail.rowIndex,
      onClose: () => {
        detailPanelRef.current?.collapse();
        setSelectedDetail(null);
      },
    });
  }, [selectedDetail, detailPanel, data, getGroupRows]);

  const isMdUp = useMediaQuery("(min-width: 768px)");
  const mobileHiddenColumns = React.useMemo(() => {
    if (isMdUp) return {} as VisibilityState;
    const next: VisibilityState = {};
    for (const column of columns) {
      if (column.meta?.hideBelowMd && typeof column.id === "string") {
        next[column.id] = false;
      }
    }
    return next;
  }, [columns, isMdUp]);
  const [rowSelection, setRowSelection] = React.useState({});
  const [localColumnVisibility, setLocalColumnVisibility] =
    React.useState<VisibilityState>(initialColumnVisibility ?? {});
  const useControlledColumnVisibility = externalColumnVisibility !== undefined;
  const columnVisibility = React.useMemo(
    () => ({
      ...mobileHiddenColumns,
      ...initialColumnVisibility,
      ...(useControlledColumnVisibility
        ? externalColumnVisibility
        : localColumnVisibility),
      ...updatedColumnVisibilityConfig,
    }),
    [
      mobileHiddenColumns,
      initialColumnVisibility,
      useControlledColumnVisibility,
      externalColumnVisibility,
      localColumnVisibility,
      updatedColumnVisibilityConfig,
    ],
  );
  const [columnPinning, setColumnPinning] = React.useState<ColumnPinningState>(
    initialColumnPinning ?? {},
  );
  const [columnFilters, setColumnFilters] = React.useState<ColumnFiltersState>(
    [],
  );
  const [globalFilter, setGlobalFilter] = React.useState(
    externalGlobalFilter || "",
  );
  const [localSorting, setLocalSorting] = React.useState<SortingState>([]);
  const [expanded, setExpanded] = React.useState<ExpandedState>({});

  const useServerPagination = Boolean(serverPagination);
  /** Con paginación de servidor: sort/filter/page solo vía API (sin lógica en cliente). */
  const useServerMode = useServerPagination;
  const useServerSorting =
    useServerMode || Boolean(serverPagination?.onSortingChange);
  const sortingFromServer = serverPagination?.sorting;
  const sorting =
    sortingFromServer !== undefined ? sortingFromServer : localSorting;

  // Sincronizar filtro global externo con estado interno
  React.useEffect(() => {
    if (externalGlobalFilter !== undefined) {
      setGlobalFilter(externalGlobalFilter);
    }
  }, [externalGlobalFilter]);

  // Manejar cambios en el filtro global
  const handleGlobalFilterChange = React.useCallback(
    (value: string) => {
      setGlobalFilter(value);
      if (onGlobalFilterChange) {
        onGlobalFilterChange(value);
      }
    },
    [onGlobalFilterChange],
  );

  // Estado de paginación local o del servidor
  const [pagination, setPagination] = React.useState<PaginationState>({
    pageIndex: serverPagination?.pageIndex ?? 0,
    pageSize: serverPagination?.pageSize ?? 10,
  });

  // Sincronizar estado interno con serverPagination cuando cambie (después de actualización del servidor)
  // Solo actualizar si los valores realmente cambiaron para evitar loops
  React.useEffect(() => {
    if (serverPagination) {
      setPagination((prev) => {
        const newPageIndex = serverPagination.pageIndex;
        const newPageSize = serverPagination.pageSize;

        // Solo actualizar si realmente cambió
        if (prev.pageIndex !== newPageIndex || prev.pageSize !== newPageSize) {
          return {
            pageIndex: newPageIndex,
            pageSize: newPageSize,
          };
        }
        return prev;
      });
    }
  }, [
    serverPagination?.pageIndex,
    serverPagination?.pageSize,
    serverPagination,
  ]);

  // Manejar cambios de paginación
  const handlePaginationChange = React.useCallback(
    (
      updaterOrValue:
        | PaginationState
        | ((old: PaginationState) => PaginationState),
    ) => {
      const newPagination =
        typeof updaterOrValue === "function"
          ? updaterOrValue(pagination)
          : updaterOrValue;

      setPagination(newPagination);
      if (serverPagination?.onPaginationChange) {
        serverPagination.onPaginationChange(
          newPagination.pageIndex,
          newPagination.pageSize,
        );
      }
    },
    [pagination, serverPagination],
  );

  const handleSortingChange = React.useCallback(
    (updater: Updater<SortingState>) => {
      const next = typeof updater === "function" ? updater(sorting) : updater;

      if (sortingFromServer !== undefined) {
        serverPagination?.onSortingChange?.(next);
      } else {
        setLocalSorting(next);
        serverPagination?.onSortingChange?.(next);
      }
    },
    [sorting, sortingFromServer, serverPagination],
  );

  const handleColumnVisibilityChange = React.useCallback(
    (updater: Updater<VisibilityState>) => {
      const next =
        typeof updater === "function" ? updater(columnVisibility) : updater;

      const persisted = { ...next };
      if (updatedColumnVisibilityConfig) {
        for (const key of Object.keys(updatedColumnVisibilityConfig)) {
          delete persisted[key];
        }
      }

      if (useControlledColumnVisibility && onColumnVisibilityChange) {
        onColumnVisibilityChange(persisted);
      } else {
        setLocalColumnVisibility(persisted);
      }
    },
    [
      columnVisibility,
      updatedColumnVisibilityConfig,
      useControlledColumnVisibility,
      onColumnVisibilityChange,
    ],
  );

  const bulkSelectionColumn = React.useMemo<ColumnDef<TData, TValue>>(
    () => ({
      id: "select",
      header: ({ table: t }) => (
        <Checkbox
          checked={t.getIsAllPageRowsSelected()}
          indeterminate={
            t.getIsSomePageRowsSelected() && !t.getIsAllPageRowsSelected()
          }
          onCheckedChange={(value) => t.toggleAllPageRowsSelected(!!value)}
          aria-label="Seleccionar todas las filas de esta página"
        />
      ),
      cell: ({ row }) => (
        <Checkbox
          checked={row.getIsSelected()}
          onCheckedChange={(value) => row.toggleSelected(!!value)}
          aria-label="Seleccionar fila"
          onClick={(e) => e.stopPropagation()}
        />
      ),
      enableSorting: false,
      enableHiding: false,
      size: 40,
    }),
    [],
  );

  const mergedColumns = React.useMemo(() => {
    if (isGrouped) return [];
    if (!bulkActions) return columns;
    return [bulkSelectionColumn, ...columns];
  }, [bulkActions, bulkSelectionColumn, columns, isGrouped]);

  const table = useReactTable({
    data: isGrouped ? [] : data,
    columns: mergedColumns,
    getRowCanExpand,
    getRowId: (row, index) => {
      const r = row as Record<string, unknown>;
      return typeof r.id === "string" ? r.id : String(index);
    },
    state: {
      sorting,
      columnVisibility,
      columnPinning,
      rowSelection,
      columnFilters,
      globalFilter,
      pagination,
      expanded,
    },
    onColumnPinningChange: setColumnPinning,
    enableColumnPinning: Boolean(
      initialColumnPinning?.left?.length || initialColumnPinning?.right?.length,
    ),
    onExpandedChange: setExpanded,
    enableRowSelection: true,
    getSubRows,
    onRowSelectionChange: setRowSelection,
    onSortingChange: useServerSorting ? handleSortingChange : setLocalSorting,
    onColumnFiltersChange: (updaterOrValue) => {
      const newFilters =
        typeof updaterOrValue === "function"
          ? updaterOrValue(columnFilters)
          : updaterOrValue;
      setColumnFilters(newFilters);
      if (onFacetedFilterChange) {
        // Find which filter changed
        newFilters.forEach((filter) => {
          const oldFilter = columnFilters.find((f) => f.id === filter.id);
          if (!oldFilter || oldFilter.value !== filter.value) {
            onFacetedFilterChange(filter.id, filter.value);
          }
        });
        // Also handle reset/removal
        columnFilters.forEach((filter) => {
          if (!newFilters.find((f) => f.id === filter.id)) {
            onFacetedFilterChange(filter.id, undefined);
          }
        });
      }
    },
    onGlobalFilterChange: handleGlobalFilterChange,
    onColumnVisibilityChange: handleColumnVisibilityChange,
    onPaginationChange: handlePaginationChange,
    getCoreRowModel: getCoreRowModel(),
    // En modo servidor no se aplican filter/sort/page en cliente: los datos ya vienen listos de la API.
    getFilteredRowModel: useServerMode ? undefined : getFilteredRowModel(),
    getPaginationRowModel: useServerMode ? undefined : getPaginationRowModel(),
    getSortedRowModel: useServerMode ? undefined : getSortedRowModel(),
    getFacetedRowModel: useServerMode ? undefined : getFacetedRowModel(),
    getFacetedUniqueValues: useServerMode
      ? undefined
      : getFacetedUniqueValues(),
    manualSorting: useServerSorting,
    enableSortingRemoval: true,
    enableMultiSort: false,
    globalFilterFn: useServerMode ? undefined : globalFilterFn,
    filterFns: useServerMode
      ? undefined
      : {
          global: globalFilterFn,
        },
    pageCount: serverPagination?.pageCount ?? -1,
    manualPagination: useServerMode,
    manualFiltering: useServerMode || Boolean(onGlobalFilterChange),
  });

  // ─── Skeleton rows (default mode) ─────────────────────────────────────
  const renderSkeletonRows = () => {
    const leafColumns = table.getVisibleLeafColumns();

    return Array.from({ length: loadingRowsCount }).map((_, index) => (
      <TableRow key={`skeleton-${index}`}>
        {leafColumns.map((column) => (
          <TableCell
            key={`skeleton-cell-${index}-${column.id}`}
            className={getColumnPinningClassName(column, "cell")}
            style={getColumnPinningStyle(column)}
          >
            <Skeleton className="h-4 w-full" />
          </TableCell>
        ))}
      </TableRow>
    ));
  };

  // ─── Grouped mode rendering ───────────────────────────────────────────
  const groupedColCount = (groupColumns?.length ?? 0) + 1;

  const renderGroupedSkeleton = () =>
    Array.from({ length: loadingGroupsCount }).flatMap((_, gi) =>
      Array.from({ length: loadingRowsPerGroup }).map((_, ri) => (
        <TableRow
          key={`gskel-${gi}-${ri}`}
          className={cn(
            ri === loadingRowsPerGroup - 1 &&
              gi < loadingGroupsCount - 1 &&
              "border-b-4 border-b-muted",
          )}
        >
          {ri === 0 && (
            <TableCell
              rowSpan={loadingRowsPerGroup}
              className={cn("align-top border-r", groupCellClassName)}
            >
              <div className="space-y-2 p-2">
                <Skeleton className="h-4 w-28" />
                <Skeleton className="h-3 w-16" />
              </div>
            </TableCell>
          )}
          {groupColumns?.map((col) => (
            <TableCell key={col.id} className={col.className}>
              <Skeleton className="h-4 w-full" />
            </TableCell>
          ))}
        </TableRow>
      )),
    );

  const renderGroupedBody = () => {
    if (!data.length) {
      return (
        <TableRow>
          <TableCell colSpan={groupedColCount} className="h-24 text-center">
            <Empty>
              <EmptyHeader>
                <EmptyMedia variant="icon">
                  <FileQuestion className="w-10 h-10 text-muted-foreground" />
                </EmptyMedia>
                <EmptyTitle>No hay datos disponibles</EmptyTitle>
                <EmptyDescription>Agrega un nuevo registro</EmptyDescription>
              </EmptyHeader>
            </Empty>
          </TableCell>
        </TableRow>
      );
    }

    if (!getGroupRows || !renderGroupCell || !groupColumns) return null;

    return data.flatMap((group, gi) => {
      const rows = getGroupRows?.(group);
      if (rows.length === 0) return [];

      const isCollapsed = collapsedGroups.has(gi);
      const onToggle = () => toggleGroupCollapsed(gi);

      return rows.map((row, ri) => {
        const isSelected = groupedRowSelection
          ? groupedRowSelection.groupIndex === gi &&
            groupedRowSelection.rowIndex === ri
          : selectedDetail?.groupIndex === gi &&
            selectedDetail?.rowIndex === ri;

        return (
          <TableRow
            key={`g${gi}-r${ri}`}
            className={cn(
              ri === rows.length - 1 &&
                gi < data.length - 1 &&
                "border-b-4 border-b-muted",
              groupedRowsAreInteractive && "cursor-pointer hover:bg-muted/50",
              isSelected && "bg-primary/5 border-l-2 border-l-primary",
              isCollapsed && ri > 0 && "hidden",
            )}
            onClick={() => !isCollapsed && handleGroupedRowClick(gi, ri)}
            onKeyDown={(e) => {
              if (
                !isCollapsed &&
                groupedRowsAreInteractive &&
                (e.key === "Enter" || e.key === " ")
              ) {
                e.preventDefault();
                handleGroupedRowClick(gi, ri);
              }
            }}
            tabIndex={groupedRowsAreInteractive && !isCollapsed ? 0 : undefined}
          >
            {ri === 0 && (
              <TableCell
                rowSpan={isCollapsed ? 1 : rows.length}
                className={cn(
                  "align-top border-r bg-muted/30 p-0 relative cursor-pointer select-none",
                  groupCellClassName,
                )}
                onClick={(e) => {
                  e.stopPropagation();
                  onToggle();
                }}
              >
                {renderGroupCell?.(group, rows.length, isCollapsed, onToggle)}
              </TableCell>
            )}
            {!isCollapsed &&
              groupColumns?.map((col) => (
                <TableCell key={col.id} className={col.className}>
                  {col.cell(row)}
                </TableCell>
              ))}
            {isCollapsed && ri === 0 && (
              <TableCell
                colSpan={groupColumns?.length}
                className="text-xs text-muted-foreground/50 italic py-2 px-3"
              >
                {rows.length}{" "}
                {rows.length === 1 ? "asignación" : "asignaciones"}
              </TableCell>
            )}
          </TableRow>
        );
      });
    });
  };

  // ─── Grouped mode return ──────────────────────────────────────────────
  if (isGrouped) {
    const groupedTableContent = (
      <div className={cn("rounded-md border", className)}>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className={groupCellClassName}>
                {groupHeader}
              </TableHead>
              {groupColumns?.map((col) => (
                <TableHead key={col.id} className={col.headerClassName}>
                  {col.header}
                </TableHead>
              ))}
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? renderGroupedSkeleton() : renderGroupedBody()}
          </TableBody>
        </Table>
      </div>
    );

    return (
      <div className="space-y-4">
        {toolbarVisible && (
          <DataTableToolbar
            table={table}
            toolbarActions={
              typeof toolbarActions === "function"
                ? toolbarActions(table)
                : toolbarActions
            }
            filterPlaceholder={filterPlaceholder}
            facetedFilters={facetedFilters}
            externalFilterValue={externalFilterValue}
            onGlobalFilterChange={onGlobalFilterChange}
            filterGroupContent={filterGroupContent}
            onClearAll={onClearAll}
            hasActiveFilters={hasActiveFilters}
          />
        )}
        {detailPanel
          ? (() => {
              /*
               * `right`: tabla | detalle con resize horizontal (host con altura fija).
               * `bottom`: tabla arriba y detalle debajo apilados; el detalle hace scroll
               * en una caja (sin resize vertical, que se sentía “al revés”).
               */
              const placement = detailPanel.placement ?? "bottom";
              const isHorizontal = placement === "right";
              const showSplit = Boolean(selectedDetail);

              if (!showSplit) {
                return groupedTableContent;
              }

              if (!isHorizontal) {
                return (
                  <div className="flex w-full flex-col gap-3">
                    {groupedTableContent}
                    <div className="min-h-48 max-h-[min(60vh,32rem)] overflow-y-auto overflow-x-hidden rounded-md border bg-card">
                      {renderDetailPanel()}
                    </div>
                  </div>
                );
              }

              const hostClass = "h-[min(75vh,56rem)] min-h-80 w-full";

              return (
                <div className={hostClass}>
                  <ResizablePanelGroup
                    orientation="horizontal"
                    className="h-full"
                  >
                    <ResizablePanel
                      defaultSize={100}
                      minSize={30}
                      className="min-w-0"
                    >
                      <div className="h-full min-w-0 overflow-auto">
                        {groupedTableContent}
                      </div>
                    </ResizablePanel>
                    <ResizableHandle
                      withHandle={detailPanel.showHandle ?? true}
                      className="mx-1 shrink-0"
                    />
                    <ResizablePanel
                      panelRef={detailPanelRef}
                      defaultSize={0}
                      minSize={detailPanel.minSize ?? 20}
                      maxSize={detailPanel.maxSize ?? 70}
                      collapsible
                      collapsedSize={0}
                      className="min-w-0"
                      onResize={(size, _id, prevSize) => {
                        if (
                          size.asPercentage === 0 &&
                          prevSize &&
                          prevSize.asPercentage > 0
                        ) {
                          setSelectedDetail(null);
                        }
                      }}
                    >
                      <div className="h-full overflow-auto rounded-md border">
                        {renderDetailPanel()}
                      </div>
                    </ResizablePanel>
                  </ResizablePanelGroup>
                </div>
              );
            })()
          : groupedTableContent}
        <DataTablePagination
          table={table}
          serverPagination={serverPagination}
        />
      </div>
    );
  }

  const hasColumnPinning = Boolean(
    initialColumnPinning?.left?.length || initialColumnPinning?.right?.length,
  );

  // ─── Default mode return ──────────────────────────────────────────────
  return (
    <div className="space-y-4 min-w-0">
      {toolbarVisible && (
        <div className="space-y-3">
          <DataTableToolbar
            table={table}
            toolbarActions={toolbarActions}
            filterPlaceholder={filterPlaceholder}
            facetedFilters={facetedFilters}
            externalFilterValue={externalFilterValue}
            onGlobalFilterChange={onGlobalFilterChange}
            filterGroupContent={filterGroupContent}
            onClearAll={onClearAll}
            hasActiveFilters={hasActiveFilters}
          />
          {toolbarFooter}
        </div>
      )}
      <div className={cn("rounded-md border min-w-0", className)}>
        <Table className={hasColumnPinning ? "w-max min-w-full" : undefined}>
          <TableHeader>
            {table.getHeaderGroups().map((headerGroup) => (
              <TableRow key={headerGroup.id}>
                {headerGroup.headers.map((header) => (
                  <TableHead
                    key={header.id}
                    colSpan={header.colSpan}
                    className={getColumnPinningClassName(header.column, "head")}
                    style={getColumnPinningStyle(header.column)}
                  >
                    {header.isPlaceholder
                      ? null
                      : flexRender(
                          header.column.columnDef.header,
                          header.getContext(),
                        )}
                  </TableHead>
                ))}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {isLoading ? (
              renderSkeletonRows()
            ) : table.getRowModel().rows?.length ? (
              table.getRowModel().rows.map((row) => (
                <React.Fragment key={row.id}>
                  <TableRow
                    data-state={row.getIsSelected() && "selected"}
                    onClick={(event) => {
                      // Only handle clicks directly on the table row or its cells,
                      // not on interactive elements or portaled content.
                      // NOTE: React events bubble through the React tree, not the
                      // DOM tree, so clicks inside portaled dropdowns (Radix Select,
                      // AutoComplete/cmdk) still reach this row handler even though
                      // the DOM nodes live outside the row. We must explicitly bail
                      // on those floating surfaces to avoid spurious row navigation.
                      const target = event.target as HTMLElement;
                      const isInteractive = target.closest(
                        "button, a, input, select, textarea, [role='menuitem'], [role='option'], [role='listbox'], [role='dialog'], [data-radix-collection-item], [data-slot='select-content'], [data-autocomplete-dropdown]",
                      );
                      if (isInteractive) return;
                      if (expandOnRowClick) row.toggleExpanded();
                      onClickRow?.(row.original, event);
                    }}
                    className={cn(
                      "group",
                      row.getIsExpanded() && "bg-muted",
                      (onClickRow || expandOnRowClick) &&
                        "cursor-pointer hover:bg-muted/50",
                      // Lógica para tachar filas completas
                      strikethroughCondition?.(row.original) ||
                        (strikethroughField &&
                          strikethroughValue !== undefined &&
                          row.original[strikethroughField] ===
                            strikethroughValue)
                        ? "line-through opacity-60"
                        : "",
                      activeRowCondition?.(row.original) ? "bg-muted/70" : "",
                      lockedRowCondition?.(row.original)
                        ? "bg-amber-50/70 dark:bg-amber-950/30"
                        : "",
                    )}
                    title={
                      lockedRowCondition?.(row.original)
                        ? "Protegido por un proceso activo"
                        : undefined
                    }
                  >
                    {row.getVisibleCells().map((cell, cellIndex) => (
                      <TableCell
                        key={cell.id}
                        className={getColumnPinningClassName(
                          cell.column,
                          "cell",
                        )}
                        style={getColumnPinningStyle(cell.column)}
                      >
                        {cellIndex === 0 &&
                        lockedRowCondition?.(row.original) ? (
                          <div className="flex items-center gap-1.5">
                            {flexRender(
                              cell.column.columnDef.cell,
                              cell.getContext(),
                            )}
                            <span
                              className="inline-flex shrink-0 items-center rounded bg-amber-100 px-1 py-0.5 text-[10px] font-medium text-amber-800 dark:bg-amber-950 dark:text-amber-300"
                              title="Protegido por un proceso activo"
                            >
                              Protegido
                            </span>
                          </div>
                        ) : (
                          flexRender(
                            cell.column.columnDef.cell,
                            cell.getContext(),
                          )
                        )}
                      </TableCell>
                    ))}
                  </TableRow>
                  {row.getIsExpanded() && (
                    <TableRow key={row.id} className="bg-muted/50">
                      <TableCell colSpan={mergedColumns.length}>
                        {renderExpandedRow
                          ? renderExpandedRow(row.original) // Renderizado dinámico
                          : "No hay datos disponibles"}
                      </TableCell>
                    </TableRow>
                  )}
                </React.Fragment>
              ))
            ) : (
              <TableRow>
                <TableCell
                  colSpan={mergedColumns.length}
                  className="h-24 text-center"
                >
                  <Empty>
                    <EmptyHeader>
                      <EmptyMedia variant="icon">
                        <FileQuestion className="w-10 h-10 text-muted-foreground" />
                      </EmptyMedia>
                      <EmptyTitle>No hay datos disponibles</EmptyTitle>
                      <EmptyDescription>
                        Agrega un nuevo registro
                      </EmptyDescription>
                    </EmptyHeader>
                  </Empty>
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </div>
      <DataTablePagination table={table} serverPagination={serverPagination} />
      {bulkActions && (
        <DataTableBulkActionsToolbar
          entityName={bulkActionsEntityName}
          table={table}
        >
          {typeof bulkActions === "function" ? bulkActions(table) : bulkActions}
        </DataTableBulkActionsToolbar>
      )}
    </div>
  );
}

export { DataTableBulkActionsToolbar } from "./data-table-bulk-actions";
