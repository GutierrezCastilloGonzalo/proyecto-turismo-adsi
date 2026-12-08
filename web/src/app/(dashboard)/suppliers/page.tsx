import type { Metadata } from "next";

import { SuppliersListView } from "./_components/suppliers-list-view";

export const metadata: Metadata = {
  title: "Proveedores",
  description: "Gestión del catálogo de proveedores",
};

export default function SuppliersPage() {
  return <SuppliersListView />;
}
