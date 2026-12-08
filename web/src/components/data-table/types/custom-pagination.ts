import type { SortingState } from "@tanstack/react-table";
import type { components } from "@/lib/api-types";

export type CustomPaginationTableParams = {
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
};

//In tanstack table pageIndex is used instead of page
export type ServerPaginationChangeEventCallback = (
  pageIndex: number,
  pageSize: number,
) => void;

export type ServerSortingChangeCallback = (sorting: SortingState) => void;

export type ApiSortDirection = components["schemas"]["SortDirection"];

/**
 * Convierte el orden de TanStack Table a SortBy / SortDir del API.
 * Solo se envía el primer criterio (un orden activo; al cambiar de columna se reemplaza el anterior).
 * Opcionalmente mapea `column.id` → nombre de campo del backend.
 */
export function sortingStateToApiSort(
  sorting: SortingState,
  columnIdToSortBy?: Record<string, string>,
): { sortBy?: string[]; sortDir?: ApiSortDirection[] } {
  const first = sorting[0];
  if (!first) {
    return {};
  }
  const sortBy = [columnIdToSortBy?.[first.id] ?? first.id];
  const sortDir: ApiSortDirection[] = [first.desc ? "Desc" : "Asc"];
  return { sortBy, sortDir };
}

/**
   * Si la API retorna una paginación que comienza con 1 debemos procesar el index de la paginación para Tanstack Table
   * @example
   * {
        pageIndex: pagination.page - 1, // TanStack Table usa 0-indexed, nuestro API usa 1-indexed
        pageSize: pagination.pageSize,
        pageCount: pagination.totalPages,
        total: pagination.total,
        onPaginationChange: (pageIndex, pageSize) => {
          // Convertir de 0-indexed a 1-indexed para el API
          onPaginationChange(pageIndex + 1, pageSize);
        },
      }
   */
export type ServerPaginationTanstackTableConfig = {
  pageIndex: number;
  pageSize: number;
  pageCount: number;
  total: number;
  onPaginationChange: ServerPaginationChangeEventCallback;
  /**
   * Si defines `onSortingChange`, la tabla usa `manualSorting` y no ordena en cliente:
   * debes enviar SortBy/SortDir al backend y devolver datos ya ordenados.
   */
  sorting?: SortingState;
  onSortingChange?: ServerSortingChangeCallback;
};
