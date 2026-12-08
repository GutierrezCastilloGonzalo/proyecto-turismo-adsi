"use client";

import { backend } from "@/lib/api";

export function useReversalReasons(enabled = true) {
  return backend.useQuery("get", "/api/reversal-reasons", {}, { enabled });
}

export function useBookingTransitions(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/bookings/{id}/transitions",
    { params: { path: { id: bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}
