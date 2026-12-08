"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const ROSTER_PATH = "/api/bookings/{bookingId}/passengers";

/**
 * Cargar, editar o archivar un pasajero cambia los contadores del roster de la reserva.
 * No toca cobranzas: quién viaja y quién paga son cosas distintas.
 */
const PASSENGER_INVALIDATES = [ROSTER_PATH] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export type BookingRoster = components["schemas"]["BookingRosterResponse"];
export type PassengerItem = components["schemas"]["PassengerResponse"];
export type ArchivedPassenger = PassengerItem;

export function useBookingRoster(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    ROSTER_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

export function useCreatePassenger() {
  const mutation = backend.useMutation(
    "post",
    "/api/bookings/{bookingId}/passengers",
    {
      meta: { invalidates: PASSENGER_INVALIDATES },
      onSuccess: () => toast.success("Pasajero agregado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo agregar el pasajero")),
    },
  );

  return {
    createAsync: (
      bookingId: string,
      body: components["schemas"]["CreatePassengerRequest"],
    ) => mutation.mutateAsync({ params: { path: { bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdatePassenger() {
  const mutation = backend.useMutation("put", "/api/passengers/{passengerId}", {
    meta: { invalidates: PASSENGER_INVALIDATES },
    // Sin toast de éxito: la grilla guarda al salir de cada campo y un toast por
    // celda sería ruido constante. El error sí avisa.
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo guardar el pasajero")),
  });

  return {
    updateAsync: (
      passengerId: string,
      body: components["schemas"]["UpdatePassengerRequest"],
    ) => mutation.mutateAsync({ params: { path: { passengerId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useTogglePassenger() {
  const deactivate = backend.useMutation(
    "patch",
    "/api/passengers/{passengerId}/deactivate",
    {
      meta: { invalidates: PASSENGER_INVALIDATES },
      onSuccess: () => toast.success("Pasajero archivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo archivar el pasajero")),
    },
  );

  const activate = backend.useMutation(
    "patch",
    "/api/passengers/{passengerId}/activate",
    {
      meta: { invalidates: PASSENGER_INVALIDATES },
      onSuccess: () => toast.success("Pasajero reactivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo reactivar el pasajero")),
    },
  );

  return {
    deactivateAsync: (passengerId: string) =>
      deactivate.mutateAsync({ params: { path: { passengerId } } }),
    activateAsync: (passengerId: string) =>
      activate.mutateAsync({ params: { path: { passengerId } } }),
    isPending: deactivate.isPending || activate.isPending,
  };
}
