import type { Metadata } from "next";

import { DestinationsListView } from "./_components/destinations-list-view";

export const metadata: Metadata = {
  title: "Destinos",
  description: "Gestión del catálogo de destinos",
};

export default function DestinationsPage() {
  return <DestinationsListView />;
}
