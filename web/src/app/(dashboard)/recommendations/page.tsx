import type { Metadata } from "next";

import { RecommendationsListView } from "./_components/recommendations-list-view";

export const metadata: Metadata = {
  title: "Recomendaciones",
  description: "Gestión del catálogo de recomendaciones",
};

export default function RecommendationsPage() {
  return <RecommendationsListView />;
}
