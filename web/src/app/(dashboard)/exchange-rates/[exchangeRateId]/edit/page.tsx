import { redirect } from "next/navigation";

type LegacyEditExchangeRatePageProps = {
  params: Promise<{ exchangeRateId: string }>;
};

export default async function LegacyEditExchangeRatePage({
  params,
}: LegacyEditExchangeRatePageProps) {
  const { exchangeRateId } = await params;
  redirect(`/exchange-rates/${exchangeRateId}`);
}
