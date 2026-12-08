import type { Metadata } from "next";

import { RecommendationCreateView } from "../_components/recommendation-create-view";

export const metadata: Metadata = {
  title: "Nueva recomendación",
  description: "Crear una nueva recomendación del catálogo",
};

export default function NewRecommendationPage() {
  return <RecommendationCreateView />;
}
