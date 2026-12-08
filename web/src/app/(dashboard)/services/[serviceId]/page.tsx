import type { Metadata } from "next";

import { ServiceEditView } from "../_components/service-edit-view";

type ServiceDetailPageProps = {
  params: Promise<{ serviceId: string }>;
};

export const metadata: Metadata = {
  title: "Servicio",
  description: "Detalle y edición de servicio",
};

export default async function ServiceDetailPage({
  params,
}: ServiceDetailPageProps) {
  const { serviceId } = await params;
  return <ServiceEditView serviceId={serviceId} />;
}
