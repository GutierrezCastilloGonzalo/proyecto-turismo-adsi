import type { Metadata } from "next";

import { CustomerEditView } from "../_components/customer-edit-view";

type CustomerDetailPageProps = {
  params: Promise<{ customerId: string }>;
};

export const metadata: Metadata = {
  title: "Cliente",
  description: "Detalle y edición de cliente",
};

export default async function CustomerDetailPage({
  params,
}: CustomerDetailPageProps) {
  const { customerId } = await params;
  return <CustomerEditView customerId={customerId} />;
}
