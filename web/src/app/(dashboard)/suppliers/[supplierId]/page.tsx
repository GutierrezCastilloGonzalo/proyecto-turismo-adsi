import type { Metadata } from "next";

import { SupplierEditView } from "../_components/supplier-edit-view";

type SupplierDetailPageProps = {
  params: Promise<{ supplierId: string }>;
};

export const metadata: Metadata = {
  title: "Proveedor",
  description: "Detalle y edición de proveedor",
};

export default async function SupplierDetailPage({
  params,
}: SupplierDetailPageProps) {
  const { supplierId } = await params;
  return <SupplierEditView supplierId={supplierId} />;
}
