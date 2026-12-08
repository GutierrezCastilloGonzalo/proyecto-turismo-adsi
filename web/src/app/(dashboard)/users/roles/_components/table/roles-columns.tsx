"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { ShieldCheckIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { isSuperAdminRole } from "../../_lib/superadmin-role";
import type { RoleDto } from "../../_types/role";
import { RoleStatusBadge } from "../role-status-badge";
import { RolesTableActions } from "./roles-table-actions";

export function rolesColumns(): ColumnDef<RoleDto>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => {
        const role = row.original;
        const protectedRole = isSuperAdminRole(role.name);
        return (
          <div className="flex items-center gap-2 font-medium">
            <ShieldCheckIcon className="size-4 shrink-0 text-muted-foreground" />
            <Link
              href={`/users/roles/${role.id}`}
              className={cn(
                "hover:underline",
                !role.isActive && "text-muted-foreground italic",
              )}
              onClick={(event) => event.stopPropagation()}
            >
              {role.name}
            </Link>
            {protectedRole ? (
              <span className="text-xs font-normal text-muted-foreground">
                sistema
              </span>
            ) : null}
          </div>
        );
      },
    },
    {
      id: "description",
      meta: { title: "Descripción", hideBelowMd: true },
      accessorKey: "description",
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader
          column={column}
          table={table}
          title="Descripción"
        />
      ),
      cell: ({ row }) => (
        <span
          className={cn(
            "text-muted-foreground",
            !row.original.isActive && "italic",
          )}
        >
          {row.original.description || "Sin descripción"}
        </span>
      ),
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <RoleStatusBadge isActive={row.original.isActive} />,
    },
    {
      id: "permissions",
      meta: { title: "Permisos" },
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Permisos" />
      ),
      cell: ({ row }) => {
        if (isSuperAdminRole(row.original.name)) {
          return (
            <Badge variant="outline" className="text-[10px]">
              Todos
            </Badge>
          );
        }
        const total = row.original.permissions?.length ?? 0;
        if (total === 0) {
          return (
            <span className="text-xs text-muted-foreground italic">
              Sin permisos
            </span>
          );
        }
        return (
          <Badge variant="outline" className="text-[10px]">
            {total} permiso{total !== 1 ? "s" : ""}
          </Badge>
        );
      },
    },
    {
      id: "createdAt",
      meta: { title: "Creado", hideBelowMd: true },
      accessorKey: "createdAt",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Creado" />
      ),
      cell: ({ row }) => {
        try {
          return new Intl.DateTimeFormat("es-PE", {
            dateStyle: "medium",
          }).format(new Date(row.original.createdAt));
        } catch {
          return row.original.createdAt;
        }
      },
    },
    {
      id: "actions",
      enableHiding: false,
      enableSorting: false,
      cell: ({ row }) => (
        <div onPointerDown={(event) => event.stopPropagation()}>
          <RolesTableActions role={row.original} />
        </div>
      ),
    },
  ];
}
