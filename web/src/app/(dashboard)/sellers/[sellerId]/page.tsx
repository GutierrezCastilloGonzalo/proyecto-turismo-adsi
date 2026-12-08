import type { Metadata } from "next";

import { SellerEditView } from "../_components/seller-edit-view";

type SellerDetailPageProps = {
  params: Promise<{ sellerId: string }>;
};

export const metadata: Metadata = {
  title: "Asesor",
  description: "Detalle y edición de asesor",
};

export default async function SellerDetailPage({
  params,
}: SellerDetailPageProps) {
  const { sellerId } = await params;
  return <SellerEditView sellerId={sellerId} />;
}
