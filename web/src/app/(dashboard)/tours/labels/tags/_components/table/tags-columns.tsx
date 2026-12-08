"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { LightbulbIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { TagResponse } from "../../_types/tag";
import { TagName } from "../tag-name";
import { TagStatusBadge } from "../tag-status-badge";
import { TagsTableActions } from "./tags-table-actions";

function TagNameCell({ tag }: { tag: TagResponse }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <LightbulbIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/tours/labels/tags/${tag.id}`}
        className={cn(
          "hover:underline",
          !tag.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.tag(tag.id)}
        onFocus={() => prefetch.tag(tag.id)}
      >
        <TagName tag={tag} />
      </Link>
    </div>
  );
}

export function tagsColumns(): ColumnDef<TagResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <TagNameCell tag={row.original} />,
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => <TagStatusBadge isActive={row.original.isActive} />,
    },
    {
      id: "createdAt",
      meta: { title: "Creado" },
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
          <TagsTableActions tag={row.original} />
        </div>
      ),
    },
  ];
}
