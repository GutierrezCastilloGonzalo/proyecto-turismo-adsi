import type { Metadata } from "next";

import { VariantAttributeValueCreateView } from "../../../_components/values/variant-attribute-value-create-view";

type PageProps = {
  params: Promise<{ attributeId: string }>;
};

export const metadata: Metadata = {
  title: "Nuevo valor",
  description: "Crear un valor del eje de variación",
};

export default async function NewVariantAttributeValuePage({
  params,
}: PageProps) {
  const { attributeId } = await params;
  return <VariantAttributeValueCreateView attributeId={attributeId} />;
}
