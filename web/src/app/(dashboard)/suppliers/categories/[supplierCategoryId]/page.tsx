import type { Metadata } from "next";

import { SupplierCategoryEditView } from "../_components/supplier-category-edit-view";

type SupplierCategoryDetailPageProps = {
  params: Promise<{ supplierCategoryId: string }>;
};

export const metadata: Metadata = {
  title: "Categoría de proveedor",
  description: "Detalle y edición de categoría de proveedor",
};

export default async function SupplierCategoryDetailPage({
  params,
}: SupplierCategoryDetailPageProps) {
  const { supplierCategoryId } = await params;
  return <SupplierCategoryEditView supplierCategoryId={supplierCategoryId} />;
}
