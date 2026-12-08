"use client";

import { useState } from "react";

import { UnderConstruction } from "@/components/common/under-construction";
import { PageContainer } from "@/components/layout/page-container";
import { useDashboardFilters } from "../_hooks/use-dashboard-filters";
import { type DashboardTabKey, DashboardTabs } from "./dashboard-tabs";
import { DashboardFiltersBar } from "./filters/dashboard-filters-bar";
import { DashboardFiltersSummary } from "./filters/dashboard-filters-summary";
import { DashboardSalesView } from "./sales/dashboard-sales-view";

export function DashboardView() {
  const [activeTab, setActiveTab] = useState<DashboardTabKey>("sales");
  const filtersHook = useDashboardFilters();

  return (
    <PageContainer
      pageTitle="Dashboard comercial"
      pageDescription={<DashboardFiltersSummary filtersHook={filtersHook} />}
      pageHeaderAction={<DashboardFiltersBar filtersHook={filtersHook} />}
    >
      <div className="flex flex-col gap-5">
        {/* Pestañas de módulos del dashboard */}
        <DashboardTabs activeTab={activeTab} onTabChange={setActiveTab} />

        {/* Pestaña: Ventas */}
        {activeTab === "sales" ? (
          <DashboardSalesView filters={filtersHook.filters} />
        ) : null}

        {/* Pestaña: Cobranzas */}
        {activeTab === "collections" ? (
          <UnderConstruction
            embedded
            title="Dashboard de Cobranzas"
            moduleName="Cobranzas"
            description="Métricas de cuentas por cobrar, estados de pago de reservas y conciliación financiera en desarrollo."
            showAvailableModules={false}
          />
        ) : null}

        {/* Pestaña: Operaciones */}
        {activeTab === "operations" ? (
          <UnderConstruction
            embedded
            title="Dashboard de Operaciones"
            moduleName="Operaciones"
            description="Seguimiento de salidas de tours, asignación de guías, transporte y control operativo en desarrollo."
            showAvailableModules={false}
          />
        ) : null}
      </div>
    </PageContainer>
  );
}
