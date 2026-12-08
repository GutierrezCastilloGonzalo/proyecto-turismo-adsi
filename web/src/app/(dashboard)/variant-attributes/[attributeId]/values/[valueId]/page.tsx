import type { Metadata } from "next";

import { VariantAttributeValueEditView } from "../../../_components/values/variant-attribute-value-edit-view";

type PageProps = {
  params: Promise<{ attributeId: string; valueId: string }>;
};

export const metadata: Metadata = {
  title: "Valor del eje",
  description: "Detalle y edición de un valor del eje de variación",
};

export default async function VariantAttributeValueDetailPage({
  params,
}: PageProps) {
  const { attributeId, valueId } = await params;
  return (
    <VariantAttributeValueEditView
      attributeId={attributeId}
      valueId={valueId}
    />
  );
}
