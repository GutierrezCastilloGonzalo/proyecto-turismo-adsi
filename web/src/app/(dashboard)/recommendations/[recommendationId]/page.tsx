import type { Metadata } from "next";

import { RecommendationEditView } from "../_components/recommendation-edit-view";

type RecommendationDetailPageProps = {
  params: Promise<{ recommendationId: string }>;
};

export const metadata: Metadata = {
  title: "Recomendación",
  description: "Detalle y edición de recomendación",
};

export default async function RecommendationDetailPage({
  params,
}: RecommendationDetailPageProps) {
  const { recommendationId } = await params;
  return <RecommendationEditView recommendationId={recommendationId} />;
}
