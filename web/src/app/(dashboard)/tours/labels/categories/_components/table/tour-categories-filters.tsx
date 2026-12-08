"use client";

import { CircleCheckIcon, CircleSlashIcon } from "lucide-react";
import { useMemo } from "react";

import ServerSingleFacetedFilterInfinite from "@/components/data-table/filters/server-single-faceted-filter-infinite";
import { FilterGroupItem } from "@/components/ui/filter-group";
import { cn } from "@/lib/utils";
import type { TourCategoryListFilters } from "@/stores/table-states";

type TourCategoriesFiltersProps = {
  filters: TourCategoryListFilters;
  onIsActiveChange: (value: boolean | undefined) => void;
};

export function TourCategoriesFilters({
  filters,
  onIsActiveChange,
}: TourCategoriesFiltersProps) {
  const statusOptions = useMemo(
    () => [
      {
        label: "Activos",
        value: "active",
        icon: function ActiveIcon({ className }: { className?: string }) {
          return (
            <CircleCheckIcon
              className={cn(
                "text-emerald-600 dark:text-emerald-400",
                className,
              )}
            />
          );
        },
      },
      {
        label: "Archivados",
        value: "inactive",
        icon: function InactiveIcon({ className }: { className?: string }) {
          return (
            <CircleSlashIcon
              className={cn("text-muted-foreground", className)}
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
        value={
          filters.isActive === undefined
            ? undefined
            : filters.isActive
              ? "active"
              : "inactive"
        }
        onChange={(value) =>
          onIsActiveChange(value === undefined ? undefined : value === "active")
        }
      />
    </FilterGroupItem>
  );
}
