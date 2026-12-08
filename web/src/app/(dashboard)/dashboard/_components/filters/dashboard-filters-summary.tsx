"use client";

import { Badge } from "@/components/ui/badge";
import { formatDateRangeDayMonthShort } from "@/lib/date";
import type { UseDashboardFiltersReturn } from "../../_hooks/use-dashboard-filters";

interface DashboardFiltersSummaryProps {
  filtersHook: UseDashboardFiltersReturn;
}

export function DashboardFiltersSummary({
  filtersHook,
}: DashboardFiltersSummaryProps) {
  const {
    filters,
    rangeLabel,
    comparisonRange,
    isConversionActive,
    rateSourceLabel,
  } = filtersHook;

  return (
    <div className="text-muted-foreground flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs">
      <span className="text-foreground font-medium">{rangeLabel}</span>

      {comparisonRange ? (
        <>
          <span className="opacity-40">•</span>
          <span>
            vs.{" "}
            {formatDateRangeDayMonthShort(
              comparisonRange.from,
              comparisonRange.to,
            )}
          </span>
        </>
      ) : null}

      <span className="opacity-40">•</span>
      <span>
        {filters.saleCurrency === "all"
          ? "Todas las monedas"
          : `Ventas en ${filters.saleCurrency}`}
      </span>

      {isConversionActive ? (
        <>
          <span className="opacity-40">•</span>
          <Badge
            variant="outline"
            className="h-4.5 px-1.5 text-[10px] font-normal"
          >
            Conv. a {filters.displayCurrency} ({rateSourceLabel})
          </Badge>
        </>
      ) : null}
    </div>
  );
}
