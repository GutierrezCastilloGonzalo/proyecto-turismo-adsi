import type { Metadata } from "next";

import { PayablesView } from "./_components/payables-view";

export const metadata: Metadata = {
  title: "Cuentas por pagar",
  description: "Saldo pendiente con cada proveedor, por vencimiento y moneda",
};

export default function PayablesPage() {
  return <PayablesView />;
}
