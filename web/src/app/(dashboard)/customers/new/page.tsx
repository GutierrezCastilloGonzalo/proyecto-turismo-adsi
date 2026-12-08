import type { Metadata } from "next";

import { CustomerCreateView } from "../_components/customer-create-view";

export const metadata: Metadata = {
  title: "Nuevo cliente",
  description: "Crear un nuevo cliente",
};

export default function NewCustomerPage() {
  return <CustomerCreateView />;
}
