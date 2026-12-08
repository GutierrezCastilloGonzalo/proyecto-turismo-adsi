"use client";

import { useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

function errorMessage(error: unknown, fallback: string) {
  if (error instanceof Error && error.message) return error.message;
  if (typeof error === "object" && error !== null && "detail" in error) {
    const detail = (error as { detail?: unknown }).detail;
    if (typeof detail === "string" && detail.trim()) return detail;
  }
  return fallback;
}

export function useBookingRateSyncBatch(bookingId: string) {
  const queryClient = useQueryClient();

  const preview = backend.useMutation(
    "post",
    "/api/bookings/{id}/exchange-rates/sync/preview",
  );
  const apply = backend.useMutation(
    "post",
    "/api/bookings/{id}/exchange-rates/sync",
    {
      onSuccess: () => {
        void queryClient.invalidateQueries({
          queryKey: ["get", "/api/bookings/{bookingId}/itineraries"],
        });
        void queryClient.invalidateQueries({
          queryKey: ["get", "/api/bookings/{id}"],
        });
        void queryClient.invalidateQueries({
          queryKey: ["get", "/api/pricing/exchange-rates"],
        });
      },
    },
  );

  return {
    previewAsync: (baseCurrencyCode: string, targetCurrencyCode: string) =>
      preview.mutateAsync({
        params: {
          path: { id: bookingId },
          query: { baseCurrencyCode, targetCurrencyCode },
        },
      }),
    applyAsync: (
      body: components["schemas"]["ApplyBookingExchangeRateSyncRequest"],
    ) => apply.mutateAsync({ params: { path: { id: bookingId } }, body }),
    errorMessage,
    notifySuccess: (saved: number) => {
      if (saved > 0) {
        toast.success(
          `Se sincronizó ${saved} tipo${saved === 1 ? "" : "s"} de cambio`,
        );
      }
    },
  };
}
