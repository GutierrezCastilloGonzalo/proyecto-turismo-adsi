"use client";

import { Users2Icon } from "lucide-react";
import { useSalesDemographics } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";
import { KpiCard } from "./kpi-card";

interface NewVsReturningKpiCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

export function NewVsReturningKpiCard({
  filters,
  className,
}: NewVsReturningKpiCardProps) {
  const { data, isLoading } = useSalesDemographics(filters);

  const newCount = Number(data?.newCustomersCount ?? 0);
  const returningCount = Number(data?.returningCustomersCount ?? 0);
  const total = newCount + returningCount;

  const newPct = total > 0 ? Math.round((newCount / total) * 100) : 0;
  const returningPct =
    total > 0 ? Math.round((returningCount / total) * 100) : 0;

  const value = (
    <div className="grid gap-1 text-sm font-bold tracking-tight">
      <div className="flex items-center justify-between">
        <span className="text-muted-foreground">Nuevos</span>
        <span className="text-foreground">{newCount}</span>
      </div>
      <div className="flex items-center justify-between">
        <span className="text-muted-foreground">Recurrentes</span>
        <span className="text-chart-1">{returningCount}</span>
      </div>
    </div>
  );

  const subtitle =
    total > 0
      ? `${newPct}% nuevos · ${returningPct}% recurrentes`
      : "Sin datos de pasajeros";

  return (
    <KpiCard
      title="Pasajeros Recurrentes vs Nuevos"
      icon={Users2Icon}
      iconBgClassName="bg-chart-1/15"
      iconClassName="text-chart-1"
      value={value}
      subtitle={subtitle}
      isLoading={isLoading}
      className={className}
    />
  );
}
