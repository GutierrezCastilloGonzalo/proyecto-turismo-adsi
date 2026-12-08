import type { Metadata } from "next";

import { SupplierCategoryCreateView } from "../_components/supplier-category-create-view";

export const metadata: Metadata = {
  title: "Nueva categoría de proveedor",
  description: "Crear una nueva categoría de proveedor",
};

export default function NewSupplierCategoryPage() {
  return <SupplierCategoryCreateView />;
}
