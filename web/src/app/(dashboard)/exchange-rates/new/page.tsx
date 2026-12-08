import type { Metadata } from "next";

import { ExchangeRateCreateView } from "../_components/exchange-rate-create-view";

export const metadata: Metadata = {
  title: "Nuevo tipo de cambio",
  description: "Registrar un nuevo tipo de cambio diario",
};

export default function NewExchangeRatePage() {
  return <ExchangeRateCreateView />;
}
