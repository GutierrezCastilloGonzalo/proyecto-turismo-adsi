import type { Metadata } from "next";

import { TourCreateView } from "../_components/tour-create-view";

export const metadata: Metadata = {
  title: "Nuevo tour",
  description: "Crear un nuevo paquete turístico",
};

export default function NewTourPage() {
  return <TourCreateView />;
}
