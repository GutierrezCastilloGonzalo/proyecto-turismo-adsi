"use client";

import { useMemo } from "react";

import ServerSingleFacetedFilterInfinite from "@/components/data-table/filters/server-single-faceted-filter-infinite";
import { FilterGroupItem } from "@/components/ui/filter-group";
import type { IncidentListFilters } from "@/stores/table-states";

type Props = {
  filters: IncidentListFilters;
  onStatusChange: (value: string | undefined) => void;
};

export function IncidentsFilters({ filters, onStatusChange }: Props) {
  const statusOptions = useMemo(
    () => [
      { label: "Abierta", value: "OPEN" },
      { label: "En proceso", value: "IN_PROGRESS" },
      { label: "Resuelta", value: "RESOLVED" },
      { label: "Cerrada", value: "CLOSED" },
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
