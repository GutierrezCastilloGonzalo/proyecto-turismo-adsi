import type { Metadata } from "next";

import { SellerCreateView } from "../_components/seller-create-view";

export const metadata: Metadata = {
  title: "Nuevo asesor",
  description: "Crear un nuevo asesor",
};

export default function NewSellerPage() {
  return <SellerCreateView />;
}
