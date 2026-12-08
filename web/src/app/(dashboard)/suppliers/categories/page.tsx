import type { Metadata } from "next";

import { SupplierCategoriesListView } from "./_components/supplier-categories-list-view";

export const metadata: Metadata = {
  title: "Categorías de proveedores",
  description: "Gestión del catálogo de categorías de proveedores",
};

export default function SupplierCategoriesPage() {
  return <SupplierCategoriesListView />;
}
