"use client";

import {
  addDays,
  differenceInCalendarDays,
  endOfMonth,
  startOfMonth,
  startOfYear,
  subMonths,
  subYears,
} from "date-fns";
import { useCallback, useMemo, useState } from "react";

import {
  formatDateISO,
  formatDateRangeDayMonthShort,
  parseDate,
  todayLocalISO,
} from "@/lib/date";
import type {
  ComparisonKey,
  DashboardFiltersState,
  DateRange,
  PresetKey,
  RateSourceKey,
} from "../_types/dashboard-filters";

export function calculatePresetRange(preset: PresetKey): DateRange {
  const today = parseDate(todayLocalISO());
  if (!today) return { from: "", to: "" };

  switch (preset) {
    case "today":
      return { from: formatDateISO(today), to: formatDateISO(today) };
    case "yesterday": {
      const yesterday = addDays(today, -1);
      return {
        from: formatDateISO(yesterday),
        to: formatDateISO(yesterday),
      };
    }
    case "last7":
      return {
        from: formatDateISO(addDays(today, -6)),
        to: formatDateISO(today),
      };
    case "lastMonth": {
      const lastMonth = subMonths(today, 1);
      return {
        from: formatDateISO(startOfMonth(lastMonth)),
        to: formatDateISO(endOfMonth(lastMonth)),
      };
    }
    case "thisYear":
      return {
        from: formatDateISO(startOfYear(today)),
        to: formatDateISO(today),
      };
    default:
      return {
        from: formatDateISO(startOfMonth(today)),
        to: formatDateISO(today),
      };
  }
}

export function getComparisonRange(
  comparison: ComparisonKey,
  from: string,
  to: string,
): DateRange | null {
  if (comparison === "none") return null;

  const fromDate = parseDate(from);
  const toDate = parseDate(to);
  if (!fromDate || !toDate) return null;

  if (comparison === "lastYear") {
    return {
      from: formatDateISO(subYears(fromDate, 1)),
      to: formatDateISO(subYears(toDate, 1)),
    };
  }

  const length = differenceInCalendarDays(toDate, fromDate) + 1;
  if (length <= 0) return null;

  const previousTo = addDays(fromDate, -1);
  const previousFrom = addDays(previousTo, -(length - 1));
  return {
    from: formatDateISO(previousFrom),
    to: formatDateISO(previousTo),
  };
}

const DEFAULT_PRESET: PresetKey = "thisMonth";

export function useDashboardFilters() {
  const initialRange = useMemo(() => calculatePresetRange(DEFAULT_PRESET), []);

  const [filters, setFilters] = useState<DashboardFiltersState>({
    preset: DEFAULT_PRESET,
    from: initialRange.from,
    to: initialRange.to,
    saleCurrency: "all",
    displayCurrency: "original",
    rateSource: "historical",
    manualRate: "",
    comparison: "previous",
  });

  const isConversionActive = filters.displayCurrency !== "original";

  const isRangeInvalid = useMemo(() => {
    if (!filters.from || !filters.to) return true;
    return filters.from > filters.to;
  }, [filters.from, filters.to]);

  const rangeLabel = useMemo(() => {
    if (isRangeInvalid) return "Periodo incompleto";
    return formatDateRangeDayMonthShort(filters.from, filters.to);
  }, [filters.from, filters.to, isRangeInvalid]);

  const comparisonRange = useMemo(
    () => getComparisonRange(filters.comparison, filters.from, filters.to),
    [filters.comparison, filters.from, filters.to],
  );

  const rateSourceLabel = useMemo(() => {
    if (filters.rateSource === "historical") return "Histórico";
    if (filters.rateSource === "current") return "Actual";
    return filters.manualRate ? `Manual (${filters.manualRate})` : "Manual";
  }, [filters.rateSource, filters.manualRate]);

  const setPreset = useCallback((nextPreset: PresetKey) => {
    if (nextPreset === "custom") {
      setFilters((prev) => ({ ...prev, preset: "custom" }));
      return;
    }
    const range = calculatePresetRange(nextPreset);
    setFilters((prev) => ({
      ...prev,
      preset: nextPreset,
      from: range.from,
      to: range.to,
    }));
  }, []);

  const setFrom = useCallback((from: string) => {
    setFilters((prev) => ({ ...prev, from, preset: "custom" }));
  }, []);

  const setTo = useCallback((to: string) => {
    setFilters((prev) => ({ ...prev, to, preset: "custom" }));
  }, []);

  const setSaleCurrency = useCallback((saleCurrency: string) => {
    setFilters((prev) => ({ ...prev, saleCurrency }));
  }, []);

  const setDisplayCurrency = useCallback((displayCurrency: string) => {
    setFilters((prev) => ({ ...prev, displayCurrency }));
  }, []);

  const setRateSource = useCallback((rateSource: RateSourceKey) => {
    setFilters((prev) => ({ ...prev, rateSource }));
  }, []);

  const setManualRate = useCallback((manualRate: string) => {
    setFilters((prev) => ({ ...prev, manualRate }));
  }, []);

  const setComparison = useCallback((comparison: ComparisonKey) => {
    setFilters((prev) => ({ ...prev, comparison }));
  }, []);

  const resetFilters = useCallback(() => {
    const range = calculatePresetRange(DEFAULT_PRESET);
    setFilters({
      preset: DEFAULT_PRESET,
      from: range.from,
      to: range.to,
      saleCurrency: "all",
      displayCurrency: "original",
      rateSource: "historical",
      manualRate: "",
      comparison: "previous",
    });
  }, []);

  return {
    filters,
    setFilters,
    setPreset,
    setFrom,
    setTo,
    setSaleCurrency,
    setDisplayCurrency,
    setRateSource,
    setManualRate,
    setComparison,
    resetFilters,
    isConversionActive,
    isRangeInvalid,
    rangeLabel,
    comparisonRange,
    rateSourceLabel,
  };
}

export type UseDashboardFiltersReturn = ReturnType<typeof useDashboardFilters>;
