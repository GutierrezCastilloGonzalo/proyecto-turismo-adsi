import type { Metadata } from "next";

import { ExchangeRatesListView } from "./_components/exchange-rates-list-view";

export const metadata: Metadata = {
  title: "Tipos de Cambio",
  description: "Gestión de tipos de cambio y cotizaciones de divisas",
};

export default function ExchangeRatesPage() {
  return <ExchangeRatesListView />;
}
