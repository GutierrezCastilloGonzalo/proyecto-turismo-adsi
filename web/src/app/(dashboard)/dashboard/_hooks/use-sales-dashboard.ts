"use client";

import { useMemo } from "react";

import { backend } from "@/lib/api";
import type { DashboardFiltersState } from "../_types/dashboard-filters";

export function buildSalesDashboardQueryParams(filters: DashboardFiltersState) {
  return {
    From: filters.from,
    To: filters.to,
    SaleCurrency:
      filters.saleCurrency === "all" ? undefined : filters.saleCurrency,
    DisplayCurrency:
      filters.displayCurrency === "original"
        ? undefined
        : filters.displayCurrency,
    RateSource: filters.rateSource,
    ManualRate:
      filters.rateSource === "manual" && filters.manualRate
        ? Number(filters.manualRate)
        : undefined,
    Comparison: filters.comparison === "none" ? undefined : filters.comparison,
  };
}

export function useSalesKpis(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/kpis",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}

export function useSalesEvolution(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/evolution",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}

export function useSalesCurrencyDistribution(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/currency-distribution",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}

export function useSalesSellers(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/sellers",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}

export function useSalesTopTours(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/top-tours",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}

export function useSalesDemographics(filters: DashboardFiltersState) {
  const queryParams = useMemo(
    () => buildSalesDashboardQueryParams(filters),
    [filters],
  );
  const isEnabled = Boolean(filters.from && filters.to);

  return backend.useQuery(
    "get",
    "/api/dashboard/sales/customers",
    {
      params: { query: queryParams },
    },
    {
      enabled: isEnabled,
    },
  );
}
