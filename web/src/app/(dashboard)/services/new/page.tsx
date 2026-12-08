import type { Metadata } from "next";

import { ServiceCreateView } from "../_components/service-create-view";

export const metadata: Metadata = {
  title: "Nuevo servicio",
  description: "Crear un nuevo servicio del catálogo",
};

export default function NewServicePage() {
  return <ServiceCreateView />;
}
