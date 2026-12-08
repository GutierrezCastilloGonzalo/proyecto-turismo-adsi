"use client";

import { RotateCcwIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import type { UseDashboardFiltersReturn } from "../../_hooks/use-dashboard-filters";
import { ComparisonFilter } from "./comparison-filter";
import { DisplayCurrencyFilter } from "./display-currency-filter";
import { PeriodFilter } from "./period-filter";
import { SaleCurrencyFilter } from "./sale-currency-filter";

interface DashboardFiltersBarProps {
  filtersHook: UseDashboardFiltersReturn;
}

export function DashboardFiltersBar({ filtersHook }: DashboardFiltersBarProps) {
  const {
    filters,
    isRangeInvalid,
    rateSourceLabel,
    setPreset,
    setFrom,
    setTo,
    setSaleCurrency,
    setDisplayCurrency,
    setRateSource,
    setManualRate,
    setComparison,
    resetFilters,
  } = filtersHook;

  return (
    <div className="flex flex-wrap items-center gap-1.5 sm:gap-2">
      {/* 1. Selector de periodo y fechas personalizadas */}
      <PeriodFilter
        preset={filters.preset}
        from={filters.from}
        to={filters.to}
        isRangeInvalid={isRangeInvalid}
        onPresetChange={setPreset}
        onFromChange={setFrom}
        onToChange={setTo}
      />

      <div className="bg-border/70 hidden h-4 w-px md:block" />

      {/* 2. Filtro por moneda de venta original */}
      <SaleCurrencyFilter
        value={filters.saleCurrency}
        onChange={setSaleCurrency}
      />

      {/* 3. Selector de moneda de visualización + Popover de TC */}
      <DisplayCurrencyFilter
        value={filters.displayCurrency}
        rateSource={filters.rateSource}
        rateSourceLabel={rateSourceLabel}
        manualRate={filters.manualRate}
        onChange={setDisplayCurrency}
        onRateSourceChange={setRateSource}
        onManualRateChange={setManualRate}
      />

      <div className="bg-border/70 hidden h-4 w-px md:block" />

      {/* 4. Selector de periodo de comparación */}
      <ComparisonFilter value={filters.comparison} onChange={setComparison} />

      {/* 5. Botón de restablecimiento */}
      <Button
        type="button"
        variant="ghost"
        size="sm"
        onClick={resetFilters}
        className="text-muted-foreground hover:text-foreground h-8 px-2 text-xs"
        title="Restablecer filtros"
      >
        <RotateCcwIcon className="mr-1 size-3.5" />
        <span className="hidden xl:inline">Restablecer</span>
      </Button>
    </div>
  );
}
