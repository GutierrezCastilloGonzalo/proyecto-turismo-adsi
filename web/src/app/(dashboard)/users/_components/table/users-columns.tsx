"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { UserRoundIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { isSystemSeedUser } from "../../_lib/system-seed";
import type { PanelUserListItemDto } from "../../_types/user";
import { UserStatusBadge } from "../user-status-badge";
import { UsersTableActions } from "./users-table-actions";

export function usersColumns(): ColumnDef<PanelUserListItemDto>[] {
  return [
    {
      id: "displayName",
      meta: { title: "Nombre" },
      accessorFn: (row) => row.displayName || row.email,
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => {
        const user = row.original;
        const protectedUser = isSystemSeedUser(user);
        const label = user.displayName || "Sin nombre";
        return (
          <div className="flex items-center gap-2 font-medium">
            <UserRoundIcon className="size-4 shrink-0 text-muted-foreground" />
            <Link
              href={`/users/${user.id}`}
              className={cn(
                "hover:underline",
                !user.isActive && "text-muted-foreground italic",
              )}
              onClick={(event) => event.stopPropagation()}
            >
              {label}
            </Link>
            {protectedUser ? (
              <span className="text-xs font-normal text-muted-foreground">
                sistema
              </span>
            ) : null}
          </div>
        );
      },
    },
    {
      id: "email",
      meta: { title: "Email", hideBelowMd: true },
      accessorKey: "email",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Email" />
      ),
      cell: ({ row }) => (
        <span
          className={cn(
            "text-muted-foreground",
            !row.original.isActive && "italic",
          )}
        >
          {row.original.email}
        </span>
      ),
    },
    {
      id: "roles",
      meta: { title: "Roles" },
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Roles" />
      ),
      cell: ({ row }) => {
        const roles = row.original.roles ?? [];
        if (roles.length === 0) {
          return (
            <span className="text-xs text-muted-foreground italic">
              Sin roles
            </span>
          );
        }
        return (
          <div className="flex flex-wrap gap-1">
            {roles.slice(0, 3).map((role) => (
              <Badge key={role} variant="outline" className="text-[10px]">
                {role}
              </Badge>
            ))}
            {roles.length > 3 ? (
              <Badge variant="secondary" className="text-[10px]">
                +{roles.length - 3}
              </Badge>
            ) : null}
          </div>
        );
      },
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <UserStatusBadge isActive={row.original.isActive} />,
    },
    {
      id: "mustChangePassword",
      meta: { title: "Password", hideBelowMd: true },
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Password" />
      ),
      cell: ({ row }) =>
        row.original.mustChangePassword ? (
          <Badge variant="outline" className="text-[10px]">
            Debe cambiar
          </Badge>
        ) : (
          <span className="text-xs text-muted-foreground">—</span>
        ),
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
          <UsersTableActions user={row.original} />
        </div>
      ),
    },
  ];
}
