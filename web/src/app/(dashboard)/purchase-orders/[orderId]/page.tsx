import type { Metadata } from "next";
import { Suspense } from "react";

import { Spinner } from "@/components/ui/spinner";

import { PurchaseOrderDetailView } from "../_components/purchase-order-detail-view";

type PurchaseOrderPageProps = {
  params: Promise<{ orderId: string }>;
};

export const metadata: Metadata = {
  title: "Orden de compra",
  description: "Detalle, líneas y pagos de una orden de compra a proveedor",
};

export default async function PurchaseOrderPage({
  params,
}: PurchaseOrderPageProps) {
  const { orderId } = await params;
  return (
    <Suspense
      fallback={
        <div className="flex items-center justify-center py-24">
          <Spinner className="size-6" />
        </div>
      }
    >
      <PurchaseOrderDetailView orderId={orderId} />
    </Suspense>
  );
}
