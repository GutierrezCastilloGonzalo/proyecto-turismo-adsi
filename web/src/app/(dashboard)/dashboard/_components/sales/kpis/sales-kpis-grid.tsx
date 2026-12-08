"use client";

import {
  CheckCircle2Icon,
  CircleDollarSignIcon,
  TrendingUpIcon,
  UsersIcon,
} from "lucide-react";
import { useMemo } from "react";
import { cn } from "@/lib/utils";
import { useSalesKpis } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";
import { KpiCard } from "./kpi-card";
import { NewVsReturningKpiCard } from "./new-vs-returning-kpi-card";
import { PendingQuotesKpiCard } from "./pending-quotes-kpi-card";

interface SalesKpisGridProps {
  filters: DashboardFiltersState;
  className?: string;
  cardClassName?: string;
}

function getCurrencySymbol(code?: string): string {
  if (code === "USD") return "$";
  if (code === "EUR") return "€";
  if (code === "PEN") return "S/";
  return code ? `${code} ` : "";
}

export function SalesKpisGrid({
  filters,
  className,
  cardClassName,
}: SalesKpisGridProps) {
  const { data, isLoading } = useSalesKpis(filters);

  const isConverted = filters.displayCurrency !== "original";

  const activeCurrencySymbol = useMemo(() => {
    if (filters.displayCurrency !== "original") {
      return getCurrencySymbol(filters.displayCurrency);
    }
    if (filters.saleCurrency !== "all") {
      return getCurrencySymbol(filters.saleCurrency);
    }
    return "$";
  }, [filters.displayCurrency, filters.saleCurrency]);

  const comparisonLabel = useMemo(() => {
    if (filters.comparison === "previous") return "vs. periodo anterior";
    if (filters.comparison === "lastYear") return "vs. año anterior";
    return null;
  }, [filters.comparison]);

  // Contenido de valor para ventas totales: desglose si no hay conversión y venta es "all"
  const totalSalesValue = useMemo(() => {
    if (!data) return null;

    if (isConverted || filters.saleCurrency !== "all") {
      const formatted = Number(data.totalSales ?? 0).toLocaleString("es-PE", {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      });
      return (
        <div className="font-heading text-lg xl:text-xl font-bold tracking-tight">
          {activeCurrencySymbol} {formatted}
        </div>
      );
    }

    const byCurrency = data.totalSalesByCurrency ?? [];
    if (byCurrency.length === 0) {
      return (
        <div className="font-heading text-lg xl:text-xl font-bold tracking-tight">
          $ 0.00
        </div>
      );
    }

    return (
      <div className="space-y-0.5">
        {byCurrency.map((item, idx) => {
          const sym = getCurrencySymbol(item.currency);
          const amt = Number(item.amount ?? 0).toLocaleString("es-PE", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2,
          });
          return (
            <div
              key={item.currency}
              className={
                idx === 0
                  ? "font-heading text-base xl:text-lg font-bold tracking-tight"
                  : "text-muted-foreground font-heading text-xs font-semibold"
              }
            >
              {idx > 0 ? "+ " : ""}
              {sym} {amt}
            </div>
          );
        })}
      </div>
    );
  }, [data, isConverted, filters.saleCurrency, activeCurrencySymbol]);

  const confirmedSubtitle = useMemo(() => {
    if (!data) return undefined;
    const quotes = Number(data.totalQuotesCount ?? 0);
    const confirmed = Number(data.confirmedBookingsCount ?? 0);
    return `${confirmed} confirmadas de ${quotes} cotizaciones (${Number(data.conversionRate ?? 0)}%)`;
  }, [data]);

  const paxSubtitle = useMemo(() => {
    if (!data) return undefined;
    const rev = Number(data.revPax ?? 0).toLocaleString("es-PE", {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
    return `RevPax: ${activeCurrencySymbol} ${rev}`;
  }, [data, activeCurrencySymbol]);

  const avgTicketFormatted = useMemo(() => {
    if (!data) return "0.00";
    return Number(data.averageTicket ?? 0).toLocaleString("es-PE", {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  }, [data]);

  return (
    <div className={cn("grid gap-4 sm:grid-cols-2 lg:grid-cols-4", className)}>
      {/* KPI 1: Ventas Totales */}
      <KpiCard
        title="Ventas Totales"
        icon={CircleDollarSignIcon}
        iconBgClassName="bg-primary/10"
        iconClassName="text-primary"
        value={totalSalesValue ?? "$ 0.00"}
        isLoading={isLoading}
        className={cardClassName}
        variation={
          data?.variations?.totalSalesPercentage !== null &&
          data?.variations?.totalSalesPercentage !== undefined
            ? {
                percentage: Number(data.variations.totalSalesPercentage),
                comparisonLabel,
              }
            : null
        }
      />

      {/* KPI 2: Reservas Confirmadas */}
      <KpiCard
        title="Reservas Confirmadas"
        icon={CheckCircle2Icon}
        iconBgClassName="bg-chart-2/15"
        iconClassName="text-chart-2"
        value={String(data?.confirmedBookingsCount ?? 0)}
        subtitle={confirmedSubtitle}
        isLoading={isLoading}
        className={cardClassName}
        variation={
          data?.variations?.confirmedBookingsPercentage !== null &&
          data?.variations?.confirmedBookingsPercentage !== undefined
            ? {
                percentage: Number(data.variations.confirmedBookingsPercentage),
                comparisonLabel,
              }
            : null
        }
      />

      {/* KPI 3: Ticket Promedio */}
      <KpiCard
        title="Ticket Promedio"
        icon={TrendingUpIcon}
        iconBgClassName="bg-chart-1/15"
        iconClassName="text-chart-1"
        value={`${activeCurrencySymbol} ${avgTicketFormatted}`}
        isLoading={isLoading}
        className={cardClassName}
        variation={
          data?.variations?.averageTicketPercentage !== null &&
          data?.variations?.averageTicketPercentage !== undefined
            ? {
                percentage: Number(data.variations.averageTicketPercentage),
                comparisonLabel,
              }
            : null
        }
      />

      {/* KPI 4: Pasajeros (Pax) */}
      <KpiCard
        title="Pasajeros (Pax)"
        icon={UsersIcon}
        iconBgClassName="bg-chart-4/15"
        iconClassName="text-chart-4"
        value={`${data?.totalPax ?? 0} Pax`}
        subtitle={paxSubtitle}
        isLoading={isLoading}
        className={cardClassName}
        variation={
          data?.variations?.totalPaxPercentage !== null &&
          data?.variations?.totalPaxPercentage !== undefined
            ? {
                percentage: Number(data.variations.totalPaxPercentage),
                comparisonLabel,
              }
            : null
        }
      />

      {/* KPI 5: Pasajeros Recurrentes vs Nuevos */}
      <NewVsReturningKpiCard filters={filters} className={cardClassName} />

      {/* KPI 6: Cotizaciones Pendientes */}
      <PendingQuotesKpiCard filters={filters} className={cardClassName} />
    </div>
  );
}
