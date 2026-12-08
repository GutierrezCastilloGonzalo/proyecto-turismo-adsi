import type { Metadata } from "next";

import { BookingsListView } from "./_components/bookings-list-view";

export const metadata: Metadata = {
  title: "Reservas",
  description: "Cotizaciones y reservas de tours",
};

export default function BookingsPage() {
  return <BookingsListView />;
}
