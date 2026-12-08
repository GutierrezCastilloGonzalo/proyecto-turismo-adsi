import type { Metadata } from "next";

import { SellersListView } from "./_components/sellers-list-view";

export const metadata: Metadata = {
  title: "Asesores",
  description: "Gestión del catálogo de asesores",
};

export default function SellersPage() {
  return <SellersListView />;
}
