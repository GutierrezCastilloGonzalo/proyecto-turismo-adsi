"use client";

import type { DashboardFiltersState } from "../../_types/dashboard-filters";
import { CurrencyDistributionCard } from "./charts/currency-distribution-card";
import { PaxEvolutionCard } from "./charts/pax-evolution-card";
import { SalesTrendCard } from "./charts/sales-trend-card";
import { CustomerDemographicsCard } from "./demographics/customer-demographics-card";
import { SalesKpisGrid } from "./kpis/sales-kpis-grid";
import { TopSellersCard } from "./rankings/top-sellers-card";
import { TopToursCard } from "./rankings/top-tours-card";

interface DashboardSalesViewProps {
  filters: DashboardFiltersState;
}

export function DashboardSalesView({ filters }: DashboardSalesViewProps) {
  return (
    <div className="grid grid-cols-1 items-start gap-3.5 xl:grid-cols-[240px_minmax(0,1.25fr)_minmax(0,1fr)] xl:gap-4">
      {/* Columna 1: KPIs equilibrados (240px en desktop) */}
      <div className="w-full">
        <SalesKpisGrid
          filters={filters}
          className="grid grid-cols-1 gap-2.5 sm:grid-cols-2 lg:grid-cols-4 xl:grid-cols-1"
          cardClassName="p-3.5"
        />
      </div>

      {/* Columna 2: Mapa Mundial de Calor y Demografía (Centro) */}
      <div className="w-full min-w-0 flex flex-col gap-4">
        <CustomerDemographicsCard filters={filters} />
        {/* Gráfico adicional debajo del mapa de calor */}
        <PaxEvolutionCard filters={filters} />
      </div>

      {/* Columna 3: Gráficos analíticos en 1 sola columna vertical (Derecha) */}
      <div className="grid min-w-0 grid-cols-1 gap-3 md:grid-cols-2 xl:flex xl:flex-col">
        <SalesTrendCard filters={filters} />
        <CurrencyDistributionCard filters={filters} />
        <TopSellersCard filters={filters} />
        <TopToursCard filters={filters} />
      </div>
    </div>
  );
}
