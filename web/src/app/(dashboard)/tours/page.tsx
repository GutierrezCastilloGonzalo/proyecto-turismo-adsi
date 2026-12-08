import type { Metadata } from "next";

import { ToursListView } from "./_components/tours-list-view";

export const metadata: Metadata = {
  title: "Tours",
  description: "Gestión de paquetes turísticos",
};

export default function ToursPage() {
  return <ToursListView />;
}
