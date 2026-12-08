import type { Metadata } from "next";

import { SupplierCreateView } from "../_components/supplier-create-view";

export const metadata: Metadata = {
  title: "Nuevo proveedor",
  description: "Crear un nuevo proveedor",
};

export default function NewSupplierPage() {
  return <SupplierCreateView />;
}
