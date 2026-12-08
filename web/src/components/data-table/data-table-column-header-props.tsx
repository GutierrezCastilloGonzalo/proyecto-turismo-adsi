import type { Column, Table } from "@tanstack/react-table";
import { ArrowUpDown, ChevronDown, ChevronUp, EyeOff, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { cn } from "@/lib/utils";

/** Añade orden secundario (ThenBy) si ya hay otra columna ordenada; sin esto TanStack reemplaza el sort. */
function applyColumnSort<TData, TValue>(
  column: Column<TData, TValue>,
  table: Table<TData> | undefined,
  desc: boolean,
) {
  if (!table) {
    column.toggleSorting(desc);
    return;
  }
  // Forzamos el estado exacto para evitar toggles ambiguos en server-side sorting.
  table.setSorting([{ id: column.id, desc }]);
}

interface DataTableColumnHeaderProps<TData, TValue>
  extends React.HTMLAttributes<HTMLDivElement> {
  column: Column<TData, TValue>;
  /** Necesario para orden multi-columna desde el menú Asc/Desc. */
  table?: Table<TData>;
  title: string;
  disableSorting?: boolean;
}

export function DataTableColumnHeader<TData, TValue>({
  column,
  table,
  title,
  disableSorting = false,
  className,
}: DataTableColumnHeaderProps<TData, TValue>) {
  if (!column.getCanSort() || disableSorting) {
    return <div className={cn(className)}>{title}</div>;
  }

  return (
    <div className={cn("flex items-center space-x-2", className)}>
      <DropdownMenu>
        <DropdownMenuTrigger
          render={
            <Button
              variant="ghost"
              size="sm"
              className="-ml-3 h-8 data-[state=open]:bg-accent"
            />
          }
        >
          <span>{title}</span>
          {column.getIsSorted() === "desc" ? (
            <ChevronDown className="ml-2 h-4 w-4" />
          ) : column.getIsSorted() === "asc" ? (
            <ChevronUp className="ml-2 h-4 w-4" />
          ) : (
            <ArrowUpDown className="ml-2 h-4 w-4" />
          )}
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start">
          <DropdownMenuItem
            onClick={() => applyColumnSort(column, table, false)}
          >
            <ChevronUp className="mr-2 h-3.5 w-3.5 text-muted-foreground/70" />
            Asc
          </DropdownMenuItem>
          <DropdownMenuItem
            onClick={() => applyColumnSort(column, table, true)}
          >
            <ChevronDown className="mr-2 h-3.5 w-3.5 text-muted-foreground/70" />
            Desc
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem
            onClick={() => column.clearSorting()}
            disabled={!column.getIsSorted()}
          >
            <X className="mr-2 h-3.5 w-3.5 text-muted-foreground/70" />
            Quitar orden
          </DropdownMenuItem>
          {column.getCanHide() && (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuItem onClick={() => column.toggleVisibility(false)}>
                <EyeOff className="mr-2 h-3.5 w-3.5 text-muted-foreground/70" />
                Ocultar
              </DropdownMenuItem>
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>
    </div>
  );
}
