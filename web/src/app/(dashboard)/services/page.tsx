import type { Metadata } from "next";

import { ServicesListView } from "./_components/services-list-view";

export const metadata: Metadata = {
  title: "Servicios",
  description: "Gestión del catálogo de servicios",
};

export default function ServicesPage() {
  return <ServicesListView />;
}
