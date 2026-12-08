import type { Metadata } from "next";

import { TourCategoryCreateView } from "../_components/tour-category-create-view";

export const metadata: Metadata = {
  title: "Nueva categoría",
  description: "Crear una nueva categoría de tour del catálogo",
};

export default function NewTourCategoryPage() {
  return <TourCategoryCreateView />;
}
