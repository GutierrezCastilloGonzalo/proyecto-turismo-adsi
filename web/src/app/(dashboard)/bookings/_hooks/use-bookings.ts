"use client";

import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const BOOKING_INVALIDATES = [
  "/api/bookings",
  "/api/bookings/{id}",
  "/api/bookings/{bookingId}/itineraries",
  "/api/bookings/{bookingId}/account",
  "/api/bookings/{bookingId}/passengers",
  // Cancelar/revivir la reserva anula sus borradores y cambia `bookingCancelled`.
  "/api/bookings/{bookingId}/purchase-orders",
  "/api/purchase-orders/{id}",
  "/api/purchase-orders",
] as const;

export function useCreateBooking() {
  const router = useRouter();
  const mutation = backend.useMutation("post", "/api/bookings", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: (data) => {
      toast.success("Reserva creada correctamente");
      router.push(`/bookings/${data.id}`);
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la reserva");
    },
  });

  return {
    createBookingAsync: (body: components["schemas"]["CreateBookingRequest"]) =>
      mutation.mutateAsync({ body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBooking(bookingId: string) {
  const mutation = backend.useMutation("put", "/api/bookings/{id}", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: () => {
      toast.success("Reserva actualizada");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar la reserva");
    },
  });

  return {
    updateBookingAsync: (body: components["schemas"]["UpdateBookingRequest"]) =>
      mutation.mutateAsync({ params: { path: { id: bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useConfirmBooking(bookingId: string) {
  const mutation = backend.useMutation("post", "/api/bookings/{id}/confirm", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: () => {
      toast.success("Cotización confirmada");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo confirmar la cotización");
    },
  });

  return {
    confirmBookingAsync: () =>
      mutation.mutateAsync({ params: { path: { id: bookingId } } }),
    isPending: mutation.isPending,
  };
}

export function useCancelBooking(bookingId: string) {
  const mutation = backend.useMutation("post", "/api/bookings/{id}/cancel", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: () => {
      toast.success("Reserva cancelada");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo cancelar la reserva");
    },
  });

  return {
    cancelBookingAsync: () =>
      mutation.mutateAsync({ params: { path: { id: bookingId } } }),
    isPending: mutation.isPending,
  };
}

export function useReverseBooking(bookingId: string) {
  const mutation = backend.useMutation("post", "/api/bookings/{id}/reverse", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: () => {
      toast.success("Confirmación revertida: vuelve a ser cotización");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo revertir la confirmación");
    },
  });

  return {
    reverseBookingAsync: (
      body: components["schemas"]["ReverseBookingRequest"],
    ) => mutation.mutateAsync({ params: { path: { id: bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useReviveBooking(bookingId: string) {
  const mutation = backend.useMutation("post", "/api/bookings/{id}/revive", {
    meta: { invalidates: BOOKING_INVALIDATES },
    onSuccess: () => {
      toast.success("Reserva revivida: vuelve a ser cotización");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo revivir la reserva");
    },
  });

  return {
    reviveBookingAsync: (
      body: components["schemas"]["ReverseBookingRequest"],
    ) => mutation.mutateAsync({ params: { path: { id: bookingId } }, body }),
    isPending: mutation.isPending,
  };
}
