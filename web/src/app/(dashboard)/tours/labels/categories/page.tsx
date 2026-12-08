import type { Metadata } from "next";

import { TourCategoriesListView } from "./_components/tour-categories-list-view";

export const metadata: Metadata = {
  title: "Categorías de tour",
  description: "Gestión del catálogo de categorías de tour",
};

export default function TourCategoriesPage() {
  return <TourCategoriesListView />;
}
