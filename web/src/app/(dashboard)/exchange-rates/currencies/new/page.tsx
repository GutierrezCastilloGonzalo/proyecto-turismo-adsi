import type { Metadata } from "next";

import { CurrencyCreateView } from "../_components/currency-create-view";

export const metadata: Metadata = {
  title: "Nueva moneda",
  description: "Crear una nueva moneda del catálogo",
};

export default function NewCurrencyPage() {
  return <CurrencyCreateView />;
}
