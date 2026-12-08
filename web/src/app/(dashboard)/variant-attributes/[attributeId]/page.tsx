import type { Metadata } from "next";

import { VariantAttributeEditView } from "../_components/variant-attribute-edit-view";

type VariantAttributeDetailPageProps = {
  params: Promise<{ attributeId: string }>;
};

export const metadata: Metadata = {
  title: "Eje de variación",
  description: "Detalle y edición de eje de variación",
};

export default async function VariantAttributeDetailPage({
  params,
}: VariantAttributeDetailPageProps) {
  const { attributeId } = await params;
  return <VariantAttributeEditView attributeId={attributeId} />;
}
