import type { Metadata } from "next";

import { CurrenciesListView } from "./_components/currencies-list-view";

export const metadata: Metadata = {
  title: "Monedas",
  description: "Gestión del catálogo de monedas",
};

export default function CurrenciesPage() {
  return <CurrenciesListView />;
}
