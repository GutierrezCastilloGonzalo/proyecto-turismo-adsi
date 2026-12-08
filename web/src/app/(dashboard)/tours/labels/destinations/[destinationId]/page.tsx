import type { Metadata } from "next";

import { DestinationEditView } from "../_components/destination-edit-view";

type DestinationDetailPageProps = {
  params: Promise<{ destinationId: string }>;
};

export const metadata: Metadata = {
  title: "Destino",
  description: "Detalle y edición de destino",
};

export default async function DestinationDetailPage({
  params,
}: DestinationDetailPageProps) {
  const { destinationId } = await params;
  return <DestinationEditView destinationId={destinationId} />;
}
