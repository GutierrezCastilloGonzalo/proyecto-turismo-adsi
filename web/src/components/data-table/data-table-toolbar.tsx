import type { Table } from "@tanstack/react-table";
import { X } from "lucide-react";

import { Button } from "@/components/ui/button";
import {
  FilterGroup,
  FilterGroupItem,
  FilterGroupSearch,
} from "@/components/ui/filter-group";
import { DataTableFacetedFilter } from "./data-table-faceted-filter";
import { DataTableViewOptions } from "./data-table-view-options";
import type { FacetedFilter } from "./types/faceted-filters";

interface DataTableToolbarProps<TData, TValue> {
  table: Table<TData>;
  toolbarActions?: React.ReactNode | ((table: Table<TData>) => React.ReactNode);
  filterPlaceholder?: string;
  facetedFilters?: FacetedFilter<TValue>[];
  externalFilterValue?: string;
  onGlobalFilterChange?: (value: string) => void;
  /** Nodos renderizados DENTRO del FilterGroup principal, entre la búsqueda y el limpiar.
   *  Usa FilterGroupItem + filtros con variant="inline" para conseguir el diseño unificado. */
  filterGroupContent?: React.ReactNode;
  /** Si se pasa, reemplaza la lógica de limpiar por defecto (busca + column filters).
   *  Útil cuando hay filtros externos de servidor que también hay que resetear. */
  onClearAll?: () => void;
  /** Indica si hay filtros externos activos (e.g. server filters) para mostrar el botón Limpiar
   *  aunque el buscador esté vacío. */
  hasActiveFilters?: boolean;
}

export function DataTableToolbar<TData, TValue>({
  table,
  toolbarActions,
  filterPlaceholder = "Buscar...",
  facetedFilters = [],
  externalFilterValue,
  onGlobalFilterChange,
  filterGroupContent,
  onClearAll,
  hasActiveFilters = false,
}: DataTableToolbarProps<TData, TValue>) {
  const currentFilterValue =
    externalFilterValue ?? table.getState().globalFilter ?? "";
  const isFiltered =
    table.getState().columnFilters.length > 0 || currentFilterValue !== "";

  const showClear = isFiltered || hasActiveFilters;

  const handleFilterChange = (value: string) => {
    if (onGlobalFilterChange) {
      onGlobalFilterChange(value);
    } else {
      table.setGlobalFilter(value);
    }
  };

  const handleClearFilters = () => {
    if (onClearAll) {
      onClearAll();
      return;
    }
    table.resetColumnFilters();
    if (onGlobalFilterChange) {
      onGlobalFilterChange("");
    } else {
      table.setGlobalFilter("");
    }
  };

  const facetedFilterItems = facetedFilters.map((filter) => {
    const column = table.getColumn(filter.column);
    if (!column) return null;

    return (
      <FilterGroupItem key={filter.column} className="shrink-0">
        <DataTableFacetedFilter
          column={column}
          title={filter.title}
          options={filter.options}
        />
      </FilterGroupItem>
    );
  });

  const clearFilterButton = showClear ? (
    <FilterGroupItem className="shrink-0">
      <Button
        variant="ghost"
        onClick={handleClearFilters}
        className="h-full rounded-none px-2 lg:px-3 flex items-center gap-2"
      >
        <span className="sm:flex hidden">Limpiar</span>
        <X className="h-4 w-4" />
      </Button>
    </FilterGroupItem>
  ) : null;
  const hasMobileFilterRow = facetedFilters.length > 0 || !!filterGroupContent;

  return (
    <div className="flex flex-col gap-2 md:flex-row md:items-start">
      <div className="flex w-full min-w-0 flex-col gap-2 md:flex-1">
        <FilterGroup className="min-w-0 w-full overflow-x-auto">
          <FilterGroupSearch
            placeholder={filterPlaceholder}
            value={currentFilterValue}
            onValueChange={handleFilterChange}
            className="min-w-56 flex-1 md:min-w-75"
          />
          <div className="hidden md:contents">
            {facetedFilterItems}
            {filterGroupContent}
            {clearFilterButton}
          </div>
          {!hasMobileFilterRow && (
            <div className="contents md:hidden">{clearFilterButton}</div>
          )}
        </FilterGroup>
        {hasMobileFilterRow && (
          <FilterGroup className="min-w-0 w-full overflow-x-auto md:hidden">
            {facetedFilterItems}
            {filterGroupContent}
            {clearFilterButton}
          </FilterGroup>
        )}
      </div>
      <div className="flex w-full items-center gap-2 overflow-x-auto md:w-auto md:justify-end">
        {typeof toolbarActions === "function"
          ? toolbarActions(table)
          : toolbarActions}
        <DataTableViewOptions table={table} />
      </div>
    </div>
  );
}
