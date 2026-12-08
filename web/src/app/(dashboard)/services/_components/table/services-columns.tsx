"use client";

import type { ColumnDef } from "@tanstack/react-table";
import { TicketIcon } from "lucide-react";
import Link from "next/link";

import { DataTableColumnHeader } from "@/components/data-table/data-table-column-header-props";
import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { cn } from "@/lib/utils";
import { SERVICE_TYPE_LABELS } from "../../_schemas/service-schema";
import type { ServiceResponse } from "../../_types/service";
import { ServiceName } from "../service-name";
import { ServiceStatusBadge } from "../service-status-badge";
import { ServicesTableActions } from "./services-table-actions";

function ServiceNameCell({ service }: { service: ServiceResponse }) {
  const prefetch = useIntentPrefetch();

  return (
    <div className="flex items-center gap-2 font-medium">
      <TicketIcon className="size-4 shrink-0 text-muted-foreground" />
      <Link
        href={`/services/${service.id}`}
        className={cn(
          "hover:underline",
          !service.isActive && "text-muted-foreground italic",
        )}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={() => prefetch.service(service.id)}
        onFocus={() => prefetch.service(service.id)}
      >
        <ServiceName service={service} />
      </Link>
    </div>
  );
}

export function servicesColumns(): ColumnDef<ServiceResponse>[] {
  return [
    {
      id: "name",
      meta: { title: "Nombre" },
      accessorKey: "name",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Nombre" />
      ),
      cell: ({ row }) => <ServiceNameCell service={row.original} />,
    },
    {
      id: "serviceType",
      meta: { title: "Tipo" },
      accessorKey: "serviceType",
      header: ({ column, table }) => (
        <DataTableColumnHeader column={column} table={table} title="Tipo" />
      ),
      cell: ({ row }) => (
        <span className="text-sm text-muted-foreground">
          {SERVICE_TYPE_LABELS[row.original.serviceType] ??
            row.original.serviceType}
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
        <ServiceStatusBadge isActive={row.original.isActive} />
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
          <ServicesTableActions service={row.original} />
        </div>
      ),
    },
  ];
}
