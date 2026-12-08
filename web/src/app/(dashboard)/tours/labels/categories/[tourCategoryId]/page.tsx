import type { Metadata } from "next";

import { TourCategoryEditView } from "../_components/tour-category-edit-view";

type TourCategoryDetailPageProps = {
  params: Promise<{ tourCategoryId: string }>;
};

export const metadata: Metadata = {
  title: "Categoría de tour",
  description: "Detalle y edición de categoría de tour",
};

export default async function TourCategoryDetailPage({
  params,
}: TourCategoryDetailPageProps) {
  const { tourCategoryId } = await params;
  return <TourCategoryEditView tourCategoryId={tourCategoryId} />;
}
