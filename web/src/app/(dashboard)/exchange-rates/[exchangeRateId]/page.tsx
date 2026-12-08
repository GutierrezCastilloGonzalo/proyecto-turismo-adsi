import type { Metadata } from "next";

import { ExchangeRateEditView } from "../_components/exchange-rate-edit-view";

type ExchangeRateDetailPageProps = {
  params: Promise<{ exchangeRateId: string }>;
};

export const metadata: Metadata = {
  title: "Tipo de cambio",
  description: "Detalle y edición de tipo de cambio",
};

export default async function ExchangeRateDetailPage({
  params,
}: ExchangeRateDetailPageProps) {
  const { exchangeRateId } = await params;
  return <ExchangeRateEditView exchangeRateId={exchangeRateId} />;
}
