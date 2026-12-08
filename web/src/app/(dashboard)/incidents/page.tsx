import type { Metadata } from "next";

import { IncidentsView } from "./_components/incidents-view";

export const metadata: Metadata = {
  title: "Incidencias",
  description: "Imprevistos operativos y su sobrecosto real",
};

export default function IncidentsPage() {
  return <IncidentsView />;
}
