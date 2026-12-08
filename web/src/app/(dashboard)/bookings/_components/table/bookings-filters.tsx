"use client";

import { CheckCircle2Icon, Clock3Icon, XCircleIcon } from "lucide-react";
import { useMemo } from "react";

import ServerSingleFacetedFilterInfinite from "@/components/data-table/filters/server-single-faceted-filter-infinite";
import { FilterGroupItem } from "@/components/ui/filter-group";
import { cn } from "@/lib/utils";
import type { BookingListFilters } from "@/stores/table-states";

type Props = {
  filters: BookingListFilters;
  onStatusChange: (value: string | undefined) => void;
};

export function BookingsFilters({ filters, onStatusChange }: Props) {
  const statusOptions = useMemo(
    () => [
      {
        label: "Cotización",
        value: "QUOTE",
        icon: function QuoteIcon({ className }: { className?: string }) {
          return (
            <Clock3Icon
              className={cn("text-amber-600 dark:text-amber-400", className)}
            />
          );
        },
      },
      {
        label: "Confirmada",
        value: "CONFIRMED",
        icon: function ConfirmedIcon({ className }: { className?: string }) {
          return (
            <CheckCircle2Icon
              className={cn(
                "text-emerald-600 dark:text-emerald-400",
                className,
              )}
            />
          );
        },
      },
      {
        label: "Cancelada",
        value: "CANCELLED",
        icon: function CancelledIcon({ className }: { className?: string }) {
          return (
            <XCircleIcon
              className={cn("text-rose-600 dark:text-rose-400", className)}
            />
          );
        },
      },
    ],
    [],
  );

  return (
    <FilterGroupItem className="shrink-0">
      <ServerSingleFacetedFilterInfinite
        variant="inline"
        title="Estado"
        options={statusOptions}
        value={filters.status}
        onChange={onStatusChange}
      />
    </FilterGroupItem>
  );
}
