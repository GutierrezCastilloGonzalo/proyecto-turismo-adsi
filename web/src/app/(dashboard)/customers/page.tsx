import type { Metadata } from "next";

import { CustomersListView } from "./_components/customers-list-view";

export const metadata: Metadata = {
  title: "Clientes",
  description: "Gestión del catálogo de clientes",
};

export default function CustomersPage() {
  return <CustomersListView />;
}
