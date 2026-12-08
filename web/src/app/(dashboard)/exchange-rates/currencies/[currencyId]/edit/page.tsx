import { redirect } from "next/navigation";

type LegacyEditCurrencyPageProps = {
  params: Promise<{ currencyId: string }>;
};

export default async function LegacyEditCurrencyPage({
  params,
}: LegacyEditCurrencyPageProps) {
  const { currencyId } = await params;
  redirect(`/exchange-rates/currencies/${currencyId}`);
}
