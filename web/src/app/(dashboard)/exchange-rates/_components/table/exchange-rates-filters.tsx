"use client";

import { CircleCheckIcon, CircleSlashIcon, CoinsIcon } from "lucide-react";
import { useMemo } from "react";

import { ServerDateRangeFacetedFilter } from "@/components/data-table/filters/server-date-range-faceted-filter";
import ServerSingleFacetedFilterInfinite from "@/components/data-table/filters/server-single-faceted-filter-infinite";
import { FilterGroupItem } from "@/components/ui/filter-group";
import { backend } from "@/lib/api";
import { formatDateISO, parseDate } from "@/lib/date";
import { cn } from "@/lib/utils";
import type { ExchangeRateListFilters } from "@/stores/table-states";

type ExchangeRatesFiltersProps = {
  filters: ExchangeRateListFilters;
  onFilterChange: <K extends keyof ExchangeRateListFilters>(
    key: K,
    value: ExchangeRateListFilters[K] | undefined,
  ) => void;
};

export function ExchangeRatesFilters({
  filters,
  onFilterChange,
}: ExchangeRatesFiltersProps) {
  const currenciesQuery = backend.useQuery("get", "/api/currencies", {
    params: {
      query: {
        Page: 1,
        PageSize: 100,
        IsActive: true,
      },
    },
  });

  const currencies = currenciesQuery.data?.items ?? [];

  const currencyOptions = useMemo(
    () =>
      currencies.map((c) => ({
        label: `${c.code} (${c.symbol})`,
        value: c.code,
        icon: function CurrencyIcon({ className }: { className?: string }) {
          return <CoinsIcon className={cn("size-3.5", className)} />;
        },
      })),
    [currencies],
  );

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
        label: "Inactivos",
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

  const dateFrom = useMemo(
    () => (filters.fromRateDate ? parseDate(filters.fromRateDate) : undefined),
    [filters.fromRateDate],
  );

  const dateTo = useMemo(
    () => (filters.toRateDate ? parseDate(filters.toRateDate) : undefined),
    [filters.toRateDate],
  );

  return (
    <>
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
            onFilterChange(
              "isActive",
              value === undefined ? undefined : value === "active",
            )
          }
        />
      </FilterGroupItem>

      {currencyOptions.length > 0 ? (
        <FilterGroupItem className="shrink-0">
          <ServerSingleFacetedFilterInfinite
            variant="inline"
            title="Moneda"
            options={currencyOptions}
            value={filters.baseCurrency}
            onChange={(value) => onFilterChange("baseCurrency", value)}
          />
        </FilterGroupItem>
      ) : null}

      <FilterGroupItem className="shrink-0">
        <ServerDateRangeFacetedFilter
          title="Rango de Fechas"
          filterGroupVariant="inline"
          from={dateFrom}
          to={dateTo}
          onChange={({ from, to }) => {
            onFilterChange(
              "fromRateDate",
              from ? formatDateISO(from) : undefined,
            );
            onFilterChange("toRateDate", to ? formatDateISO(to) : undefined);
          }}
        />
      </FilterGroupItem>
    </>
  );
}
