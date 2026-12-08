"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { TagsIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { SupplierCategoryResponse } from "../../_types/supplier-category";
import { SupplierCategoryStatusBadge } from "../supplier-category-status-badge";
import { SupplierCategoriesTableActions } from "./supplier-categories-table-actions";

function SupplierCategoryNameCell({
  supplierCategory,
}: {
  supplierCategory: SupplierCategoryResponse;
}) {
  const prefetch = useIntentPrefetch();
  return (
    <div className="flex items-center gap-2 font-medium">
      <TagsIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/suppliers/categories/${supplierCategory.id}`}
        className={cn(
          "hover:underline",
          !supplierCategory.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.supplierCategory(supplierCategory.id)}
        onFocus={() => prefetch.supplierCategory(supplierCategory.id)}
      >
        {supplierCategory.name}
      </Link>
    </div>
  );
}

export function supplierCategoriesColumns(): ColumnDef<SupplierCategoryResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => (
        <SupplierCategoryNameCell supplierCategory={row.original} />
      ),
    },
    {
      id: "colorHex",
      meta: { title: "Color" },
      accessorKey: "colorHex",
      enableSorting: false,
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Color" />
      ),
      cell: ({ row }) =>
        row.original.colorHex ? (
          <div className="flex items-center gap-2">
            <span
              className="size-5 rounded-full border shadow-sm"
              style={{ backgroundColor: row.original.colorHex }}
              aria-hidden="true"
            />
            <span className="font-mono text-sm">{row.original.colorHex}</span>
          </div>
        ) : (
          <span className="text-muted-foreground">Sin color</span>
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
        <SupplierCategoryStatusBadge isActive={row.original.isActive} />
      ),
    },
    {
      id: "createdAt",
      meta: { title: "Creada", hideBelowMd: true },
      accessorKey: "createdAt",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Creada" />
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
          <SupplierCategoriesTableActions supplierCategory={row.original} />
        </div>
      ),
    },
  ];
}
