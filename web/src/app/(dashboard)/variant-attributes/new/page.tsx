import type { Metadata } from "next";

import { VariantAttributeCreateView } from "../_components/variant-attribute-create-view";

export const metadata: Metadata = {
  title: "Nuevo eje de variación",
  description: "Crear un eje de variación",
};

export default function NewVariantAttributePage() {
  return <VariantAttributeCreateView />;
}
