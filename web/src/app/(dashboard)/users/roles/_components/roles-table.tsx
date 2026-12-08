"use client";

import {
  type ColumnDef,
  flexRender,
  getCoreRowModel,
  getFilteredRowModel,
  getPaginationRowModel,
  getSortedRowModel,
  type SortingState,
  useReactTable,
} from "@tanstack/react-table";
import {
  EditIcon,
  MoreHorizontalIcon,
  PowerIcon,
  ShieldCheckIcon,
  Trash2Icon,
} from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { RoleStatusBadge } from "./role-status-badge";

export type RoleTableRow = {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  permissions: string[];
};

type RolesTableProps = {
  data: RoleTableRow[];
  onEdit: (role: RoleTableRow) => void;
  onToggleStatus: (role: RoleTableRow) => void;
  onDelete: (role: RoleTableRow) => void;
  globalFilter: string;
  onGlobalFilterChange: (value: string) => void;
};

export function RolesTable({
  data,
  onEdit,
  onToggleStatus,
  onDelete,
  globalFilter,
  onGlobalFilterChange,
}: RolesTableProps) {
  const [sorting, setSorting] = useState<SortingState>([]);

  const columns: ColumnDef<RoleTableRow>[] = [
    {
      accessorKey: "name",
      header: "Nombre del Rol",
      cell: ({ row }) => {
        const isSuperadmin = row.original.name === "Superadmin";
        return (
          <div className="flex items-center gap-2">
            <div className="flex size-7 items-center justify-center rounded-md bg-primary/10 text-primary">
              <ShieldCheckIcon className="size-3.5" />
            </div>
            <div>
              <span className="font-medium text-foreground">
                {row.original.name}
              </span>
              {isSuperadmin && (
                <span className="ml-2 rounded bg-amber-500/10 px-1.5 py-0.5 text-[10px] font-medium text-amber-600 dark:text-amber-400">
                  Sistema
                </span>
              )}
            </div>
          </div>
        );
      },
    },
    {
      accessorKey: "description",
      header: "Descripción",
      cell: ({ row }) => (
        <span className="text-sm text-muted-foreground">
          {row.original.description || "—"}
        </span>
      ),
    },
    {
      accessorKey: "permissions",
      header: "Permisos",
      cell: ({ row }) => {
        const count = row.original.permissions.length;
        const isSuperadmin = row.original.name === "Superadmin";
        return (
          <span className="text-xs text-muted-foreground">
            {isSuperadmin ? "Acceso Total (*:*)" : `${count} permisos activos`}
          </span>
        );
      },
    },
    {
      accessorKey: "isActive",
      header: "Estado",
      cell: ({ row }) => <RoleStatusBadge isActive={row.original.isActive} />,
    },
    {
      id: "actions",
      header: "",
      cell: ({ row }) => {
        const role = row.original;
        const isSuperadmin = role.name === "Superadmin";

        return (
          <div className="text-right">
            <DropdownMenu>
              <DropdownMenuTrigger
                render={
                  <Button
                    variant="ghost"
                    size="icon-xs"
                    className="size-8 rounded-lg"
                  />
                }
              >
                <MoreHorizontalIcon className="size-4" />
                <span className="sr-only">Acciones</span>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="w-44">
                <DropdownMenuItem
                  onClick={() => onEdit(role)}
                  disabled={isSuperadmin}
                >
                  <EditIcon />
                  Editar permisos
                </DropdownMenuItem>
                <DropdownMenuItem
                  onClick={() => onToggleStatus(role)}
                  disabled={isSuperadmin}
                >
                  <PowerIcon />
                  {role.isActive ? "Desactivar" : "Activar"}
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => onDelete(role)}
                  disabled={isSuperadmin}
                >
                  <Trash2Icon />
                  Eliminar rol
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </div>
        );
      },
    },
  ];

  const table = useReactTable({
    data,
    columns,
    state: {
      sorting,
      globalFilter,
    },
    onSortingChange: setSorting,
    onGlobalFilterChange,
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: getSortedRowModel(),
    getFilteredRowModel: getFilteredRowModel(),
    getPaginationRowModel: getPaginationRowModel(),
  });

  return (
    <div className="rounded-xl border border-border bg-card">
      <Table>
        <TableHeader>
          {table.getHeaderGroups().map((headerGroup) => (
            <TableRow key={headerGroup.id}>
              {headerGroup.headers.map((header) => (
                <TableHead key={header.id}>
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
          {table.getRowModel().rows?.length ? (
            table.getRowModel().rows.map((row) => (
              <TableRow key={row.id}>
                {row.getVisibleCells().map((cell) => (
                  <TableCell key={cell.id}>
                    {flexRender(cell.column.columnDef.cell, cell.getContext())}
                  </TableCell>
                ))}
              </TableRow>
            ))
          ) : (
            <TableRow>
              <TableCell colSpan={columns.length} className="h-24 text-center">
                No se encontraron roles registrados.
              </TableCell>
            </TableRow>
          )}
        </TableBody>
      </Table>
    </div>
  );
}
