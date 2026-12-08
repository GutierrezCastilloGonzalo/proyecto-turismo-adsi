"use client";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { DASHBOARD_TABS_HELP } from "@/lib/help/content/dashboard";
import { useHelpTabs } from "@/lib/help/help-tabs-context";

export type DashboardTabKey = "sales" | "collections" | "operations";

interface DashboardTabsProps {
  activeTab: DashboardTabKey;
  onTabChange: (tab: DashboardTabKey) => void;
}

export function DashboardTabs({ activeTab, onTabChange }: DashboardTabsProps) {
  useHelpTabs({
    id: "dashboard",
    title: "Vistas del Dashboard",
    tabs: [
      { value: "sales", label: "Ventas" },
      { value: "collections", label: "Cobranzas" },
      { value: "operations", label: "Operaciones" },
    ],
    active: activeTab,
    help: DASHBOARD_TABS_HELP,
  });

  return (
    <div className="flex items-center justify-between">
      <Tabs
        value={activeTab}
        onValueChange={(val) => onTabChange(val as DashboardTabKey)}
        className="w-full"
      >
        <TabsList>
          <TabsTrigger value="sales" className="text-xs">
            Ventas
          </TabsTrigger>
          <TabsTrigger value="collections" className="text-xs">
            Cobranzas
          </TabsTrigger>
          <TabsTrigger value="operations" className="text-xs">
            Operaciones
          </TabsTrigger>
        </TabsList>
      </Tabs>
    </div>
  );
}
