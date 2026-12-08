import type { Metadata } from "next";

import { VariantAttributesListView } from "./_components/variant-attributes-list-view";

export const metadata: Metadata = {
  title: "Ejes de variación",
  description: "Catálogo global de ejes y valores para el tarifario de tours",
};

export default function VariantAttributesPage() {
  return <VariantAttributesListView />;
}
