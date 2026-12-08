"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { LanguagesIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { LanguageResponse } from "../../_types/language";
import { LanguageStatusBadge } from "../language-status-badge";
import { LanguagesTableActions } from "./languages-table-actions";

function LanguageCodeCell({ language }: { language: LanguageResponse }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <LanguagesIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/languages/${language.id}`}
        className={cn(
          "hover:underline",
          !language.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.language(language.id)}
        onFocus={() => prefetch.language(language.id)}
      >
        {language.code}
      </Link>
    </div>
  );
}

export function languagesColumns(
  currentDefault: LanguageResponse | null,
): ColumnDef<LanguageResponse>[] {
  return [
    {
      id: "code",
      meta: { title: "Código" },
      accessorKey: "code",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Código" />
      ),
      cell: ({ row }) => <LanguageCodeCell language={row.original} />,
    },
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => (
        <span
          className={cn(
            !row.original.isActive && "text-muted-foreground italic",
          )}
        >
          {row.original.name}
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
      cell: ({ row }) => (
        <LanguageStatusBadge
          isActive={row.original.isActive}
          isDefault={row.original.isDefault}
        />
      ),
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
          <LanguagesTableActions
            language={row.original}
            currentDefault={currentDefault}
          />
        </div>
      ),
    },
  ];
}
