import { redirect } from "next/navigation";

type LegacyEditSellerPageProps = {
  params: Promise<{ sellerId: string }>;
};

export default async function LegacyEditSellerPage({
  params,
}: LegacyEditSellerPageProps) {
  const { sellerId } = await params;
  redirect(`/sellers/${sellerId}`);
}
