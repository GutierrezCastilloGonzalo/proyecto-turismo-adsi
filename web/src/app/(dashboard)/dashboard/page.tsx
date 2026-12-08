import type { Metadata } from "next";

import { DashboardView } from "./_components/dashboard-view";

export const metadata: Metadata = {
  title: "Dashboard",
  description: "Panel principal de métricas y operaciones de Tourism Hub",
};

export default function DashboardPage() {
  return <DashboardView />;
}
