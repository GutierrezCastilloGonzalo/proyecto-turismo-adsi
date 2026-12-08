"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const BOOKING_ITEM_INVALIDATES = [
  "/api/bookings/{id}",
  "/api/bookings/{bookingId}/itineraries",
  "/api/bookings/{bookingId}/account",
  "/api/bookings/{bookingId}/passengers",
] as const;

export function useAddBookingItem(bookingId: string) {
  const mutation = backend.useMutation("post", "/api/bookings/{id}/items", {
    meta: { invalidates: BOOKING_ITEM_INVALIDATES },
    onSuccess: () => {
      toast.success("Línea agregada");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo agregar la línea");
    },
  });

  return {
    addItemAsync: (body: components["schemas"]["AddBookingItemRequest"]) =>
      mutation.mutateAsync({ params: { path: { id: bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingItem(bookingId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/bookings/{id}/items/{itemId}",
    {
      meta: { invalidates: BOOKING_ITEM_INVALIDATES },
      onSuccess: () => {
        toast.success("Línea actualizada");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar la línea");
      },
    },
  );

  return {
    updateItemAsync: (itemId: string, quantity: number) =>
      mutation.mutateAsync({
        params: { path: { id: bookingId, itemId } },
        body: { quantity },
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteBookingItem(bookingId: string) {
  const mutation = backend.useMutation(
    "delete",
    "/api/bookings/{id}/items/{itemId}",
    {
      meta: { invalidates: BOOKING_ITEM_INVALIDATES },
      onSuccess: () => {
        toast.success("Línea eliminada");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo quitar la línea");
      },
    },
  );

  return {
    deleteItemAsync: (itemId: string) =>
      mutation.mutateAsync({ params: { path: { id: bookingId, itemId } } }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingItemTexts(bookingId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/bookings/{id}/items/{itemId}/texts",
    {
      meta: { invalidates: BOOKING_ITEM_INVALIDATES },
      onSuccess: () => {
        toast.success("Textos actualizados (línea marcada como modificada)");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudieron actualizar los textos");
      },
    },
  );

  return {
    updateTextsAsync: (
      itemId: string,
      body: components["schemas"]["UpdateBookingItemTextsRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { id: bookingId, itemId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingItemCustomization(bookingId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/bookings/{id}/items/{itemId}/customization",
    {
      meta: { invalidates: BOOKING_ITEM_INVALIDATES },
      onSuccess: () => {
        toast.success("Personalización actualizada");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar");
      },
    },
  );

  return {
    updateCustomizationAsync: (
      itemId: string,
      body: components["schemas"]["UpdateBookingItemCustomizationRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { id: bookingId, itemId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useRemoveBookingItemCosts(bookingId: string) {
  const mutation = backend.useMutation(
    "delete",
    "/api/bookings/{id}/items/{itemId}/costs",
    {
      meta: { invalidates: BOOKING_ITEM_INVALIDATES },
      onSuccess: () => {
        toast.success("Costos retirados del paquete");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudieron retirar los costos");
      },
    },
  );

  return {
    removeCostsAsync: (itemId: string, costIds: string[], recalculate = true) =>
      mutation.mutateAsync({
        params: {
          path: { id: bookingId, itemId },
          query: { recalculate },
        },
        body: { costIds },
      }),
    isPending: mutation.isPending,
  };
}
