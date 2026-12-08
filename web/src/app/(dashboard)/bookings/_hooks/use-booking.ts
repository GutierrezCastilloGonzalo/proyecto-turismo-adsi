"use client";

import { backend } from "@/lib/api";

export function useBooking(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/bookings/{id}",
    { params: { path: { id: bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}
