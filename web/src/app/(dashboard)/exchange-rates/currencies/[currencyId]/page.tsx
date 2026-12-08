import type { Metadata } from "next";

import { CurrencyEditView } from "../_components/currency-edit-view";

type CurrencyDetailPageProps = {
  params: Promise<{ currencyId: string }>;
};

export const metadata: Metadata = {
  title: "Moneda",
  description: "Detalle y edición de moneda",
};

export default async function CurrencyDetailPage({
  params,
}: CurrencyDetailPageProps) {
  const { currencyId } = await params;
  return <CurrencyEditView currencyId={currencyId} />;
}
