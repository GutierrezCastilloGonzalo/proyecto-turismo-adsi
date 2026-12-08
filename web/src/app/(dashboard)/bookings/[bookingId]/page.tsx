import type { Metadata } from "next";
import { Suspense } from "react";

import { Spinner } from "@/components/ui/spinner";

import { BookingEditView } from "../_components/booking-edit-view";

type BookingDetailPageProps = {
  params: Promise<{ bookingId: string }>;
};

export const metadata: Metadata = {
  title: "Reserva",
  description: "Detalle y edición de reserva",
};

export default async function BookingDetailPage({
  params,
}: BookingDetailPageProps) {
  const { bookingId } = await params;
  return (
    <Suspense
      fallback={
        <div className="flex items-center justify-center py-24">
          <Spinner className="size-6" />
        </div>
      }
    >
      <BookingEditView bookingId={bookingId} />
    </Suspense>
  );
}
