"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type BookingItineraryResponse =
  components["schemas"]["BookingItineraryResponse"];
export type BookingItineraryCostResponse =
  components["schemas"]["BookingItineraryCostResponse"];

const ITINERARIES_PATH = "/api/bookings/{bookingId}/itineraries";

/**
 * Cambiar el itinerario puede mover el orden de los tours, recalcular montos de venta
 * y el nombre del paquete, así que se refresca también la reserva y su cuenta.
 */
const INVALIDATES = [
  ITINERARIES_PATH,
  "/api/bookings/{id}",
  "/api/bookings/{bookingId}/account",
] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useBookingItineraries(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    ITINERARIES_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

export function useCreateBookingItinerary(bookingId: string) {
  const mutation = backend.useMutation("post", ITINERARIES_PATH, {
    meta: { invalidates: INVALIDATES },
    onSuccess: () => toast.success("Día agregado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo agregar el día")),
  });
  return {
    createAsync: (
      body: components["schemas"]["CreateBookingItineraryRequest"],
    ) => mutation.mutateAsync({ params: { path: { bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingItinerary(bookingId: string) {
  const mutation = backend.useMutation("put", `${ITINERARIES_PATH}/{dayId}`, {
    meta: { invalidates: INVALIDATES },
    onSuccess: () => toast.success("Día guardado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo guardar el día")),
  });
  return {
    updateAsync: (
      dayId: string,
      body: components["schemas"]["UpdateBookingItineraryRequest"],
    ) => mutation.mutateAsync({ params: { path: { bookingId, dayId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useDeleteBookingItinerary(bookingId: string) {
  const mutation = backend.useMutation(
    "delete",
    `${ITINERARIES_PATH}/{dayId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Día eliminado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo eliminar el día")),
    },
  );
  return {
    deleteAsync: (dayId: string) =>
      mutation.mutateAsync({ params: { path: { bookingId, dayId } } }),
    isPending: mutation.isPending,
  };
}

export function useReorderBookingItineraries(bookingId: string) {
  const mutation = backend.useMutation("put", `${ITINERARIES_PATH}/order`, {
    meta: { invalidates: INVALIDATES },
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo reordenar el itinerario")),
  });
  return {
    reorderAsync: (orderedIds: string[]) =>
      mutation.mutateAsync({
        params: { path: { bookingId } },
        body: { orderedIds },
      }),
    isPending: mutation.isPending,
  };
}

export function useResetBookingItemItineraries(bookingId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/bookings/{id}/items/{itemId}/itineraries/reset",
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Itinerario restablecido desde el tour"),
      onError: (error) =>
        toast.error(
          errorMessage(error, "No se pudo restablecer el itinerario"),
        ),
    },
  );
  return {
    resetAsync: (itemId: string) =>
      mutation.mutateAsync({ params: { path: { id: bookingId, itemId } } }),
    isPending: mutation.isPending,
  };
}

export function useBookingItineraryCosts(bookingId: string) {
  const create = backend.useMutation(
    "post",
    `${ITINERARIES_PATH}/{dayId}/costs`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Costo agregado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo agregar el costo")),
    },
  );
  const update = backend.useMutation(
    "put",
    `${ITINERARIES_PATH}/{dayId}/costs/{costId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Costo actualizado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo actualizar el costo")),
    },
  );
  const remove = backend.useMutation(
    "delete",
    `${ITINERARIES_PATH}/{dayId}/costs/{costId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Costo eliminado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo eliminar el costo")),
    },
  );
  return {
    createAsync: (
      dayId: string,
      body: components["schemas"]["CreateBookingItineraryCostRequest"],
    ) => create.mutateAsync({ params: { path: { bookingId, dayId } }, body }),
    updateAsync: (
      dayId: string,
      costId: string,
      body: components["schemas"]["UpdateBookingItineraryCostRequest"],
    ) =>
      update.mutateAsync({
        params: { path: { bookingId, dayId, costId } },
        body,
      }),
    deleteAsync: (dayId: string, costId: string) =>
      remove.mutateAsync({ params: { path: { bookingId, dayId, costId } } }),
    isPending: create.isPending || update.isPending || remove.isPending,
  };
}
