"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { TagIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { TourCategoryResponse } from "../../_types/tour-category";
import { TourCategoryName } from "../tour-category-name";
import { TourCategoryStatusBadge } from "../tour-category-status-badge";
import { TourCategoriesTableActions } from "./tour-categories-table-actions";

function TourCategoryNameCell({
  tourCategory,
}: {
  tourCategory: TourCategoryResponse;
}) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <TagIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/tours/labels/categories/${tourCategory.id}`}
        className={cn(
          "hover:underline",
          !tourCategory.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.tourCategory(tourCategory.id)}
        onFocus={() => prefetch.tourCategory(tourCategory.id)}
      >
        <TourCategoryName tourCategory={tourCategory} />
      </Link>
    </div>
  );
}

export function tourCategoriesColumns(): ColumnDef<TourCategoryResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <TourCategoryNameCell tourCategory={row.original} />,
    },
    {
      id: "isActive",
      meta: { title: "Estado" },
      accessorKey: "isActive",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Estado" />
      ),
      cell: ({ row }) => (
        <TourCategoryStatusBadge isActive={row.original.isActive} />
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
          <TourCategoriesTableActions tourCategory={row.original} />
        </div>
      ),
    },
  ];
}
