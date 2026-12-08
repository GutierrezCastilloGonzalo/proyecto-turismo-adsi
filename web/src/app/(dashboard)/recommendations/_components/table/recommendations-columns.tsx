"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { LightbulbIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";

import type { RecommendationResponse } from "../../_types/recommendation";
import { RecommendationName } from "../recommendation-name";
import { RecommendationStatusBadge } from "../recommendation-status-badge";
import { RecommendationsTableActions } from "./recommendations-table-actions";

function RecommendationNameCell({
  recommendation,
}: {
  recommendation: RecommendationResponse;
}) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <LightbulbIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/recommendations/${recommendation.id}`}
        className={cn(
          "hover:underline",
          !recommendation.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.recommendation(recommendation.id)}
        onFocus={() => prefetch.recommendation(recommendation.id)}
      >
        <RecommendationName recommendation={recommendation} />
      </Link>
    </div>
  );
}

export function recommendationsColumns(): ColumnDef<RecommendationResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => (
        <RecommendationNameCell recommendation={row.original} />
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
        <RecommendationStatusBadge isActive={row.original.isActive} />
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
          <RecommendationsTableActions recommendation={row.original} />
        </div>
      ),
    },
  ];
}
