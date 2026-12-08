import type { Metadata } from "next";

import { BillingView } from "./_components/billing-view";

export const metadata: Metadata = {
  title: "Cuentas por cobrar",
  description: "Abonos por verificar y cuentas por cobrar",
};

export default function BillingPage() {
  return <BillingView />;
}
