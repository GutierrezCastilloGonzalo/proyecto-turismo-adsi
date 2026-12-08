"use client";

import { ClockIcon } from "lucide-react";
import { useSalesKpis } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";
import { KpiCard } from "./kpi-card";

interface PendingQuotesKpiCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

export function PendingQuotesKpiCard({
  filters,
  className,
}: PendingQuotesKpiCardProps) {
  const { data, isLoading } = useSalesKpis(filters);

  const quotes = Number(data?.totalQuotesCount ?? 0);
  const confirmed = Number(data?.confirmedBookingsCount ?? 0);
  const pending = Math.max(quotes - confirmed, 0);
  const pct = quotes > 0 ? Math.round((pending / quotes) * 100) : 0;

  const value = String(pending);

  const subtitle =
    quotes > 0
      ? `${pending} de ${quotes} cotizaciones (${pct}%)`
      : "Sin cotizaciones";

  return (
    <KpiCard
      title="Cotizaciones Pendientes"
      icon={ClockIcon}
      iconBgClassName="bg-chart-3/15"
      iconClassName="text-chart-3"
      value={value}
      subtitle={subtitle}
      isLoading={isLoading}
      className={className}
    />
  );
}
