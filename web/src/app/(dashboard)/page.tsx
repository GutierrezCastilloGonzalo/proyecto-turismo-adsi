import type { Metadata } from "next";

import { AppsLauncher } from "@/components/layout/apps-launcher/apps-launcher";
import { APP_NAME } from "@/lib/constants";

export const metadata: Metadata = {
  title: "Inicio - Aplicaciones",
  description: `Centro de aplicaciones de ${APP_NAME}`,
};

export default function DashboardHomePage() {
  return <AppsLauncher />;
}
