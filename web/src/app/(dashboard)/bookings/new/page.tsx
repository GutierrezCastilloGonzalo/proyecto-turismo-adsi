import type { Metadata } from "next";

import { BookingCreateView } from "../_components/booking-create-view";

export const metadata: Metadata = {
  title: "Nueva cotización",
  description: "Abrir una nueva cotización",
};

export default function NewBookingPage() {
  return <BookingCreateView />;
}
