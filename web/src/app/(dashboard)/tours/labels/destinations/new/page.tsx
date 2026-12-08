import type { Metadata } from "next";

import { DestinationCreateView } from "../_components/destination-create-view";

export const metadata: Metadata = {
  title: "Nuevo destino",
  description: "Crear un nuevo destino del catálogo",
};

export default function NewDestinationPage() {
  return <DestinationCreateView />;
}
