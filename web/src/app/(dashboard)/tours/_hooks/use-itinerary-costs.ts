"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

// El precio base sugerido se arma con estos costos: si no se invalida, al pasar a Tarifario
// se ve el cálculo viejo (y el aviso de "costos actualizados" no salta) hasta recargar.
const ITINERARY_COSTS_INVALIDATES = [
  "/api/itineraries/{itineraryId}/itinerary-costs",
  "/api/tours/{tourId}/tariff/base-price-suggestion",
] as const;

export function useItineraryCosts(itineraryId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/itineraries/{itineraryId}/itinerary-costs",
    { params: { path: { itineraryId } } },
    { enabled: Boolean(itineraryId) && enabled },
  );
}

export function useCreateItineraryCost(itineraryId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/itineraries/{itineraryId}/itinerary-costs",
    {
      meta: { invalidates: ITINERARY_COSTS_INVALIDATES },
      onSuccess: () => {
        toast.success("Costo de itinerario creado correctamente");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo crear el costo de itinerario");
      },
    },
  );

  return {
    createItineraryCostAsync: (
      body: components["schemas"]["CreateItineraryCostRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { itineraryId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useUpdateItineraryCost() {
  const mutation = backend.useMutation(
    "put",
    "/api/itinerary-costs/{itineraryCostId}",
    {
      meta: { invalidates: ITINERARY_COSTS_INVALIDATES },
      onSuccess: () => {
        toast.success("Costo de itinerario actualizado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo actualizar el costo de itinerario",
        );
      },
    },
  );

  return {
    updateItineraryCostAsync: (
      itineraryCostId: string,
      body: components["schemas"]["UpdateItineraryCostRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { itineraryCostId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteItineraryCost() {
  const mutation = backend.useMutation(
    "delete",
    "/api/itinerary-costs/{itineraryCostId}",
    {
      meta: { invalidates: ITINERARY_COSTS_INVALIDATES },
      onSuccess: () => {
        toast.success("Costo de itinerario eliminado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo eliminar el costo de itinerario",
        );
      },
    },
  );

  return {
    deleteItineraryCostAsync: (itineraryCostId: string) =>
      mutation.mutateAsync({
        params: { path: { itineraryCostId } },
      }),
    isPending: mutation.isPending,
  };
}

export function useActivateItineraryCost() {
  const mutation = backend.useMutation(
    "post",
    "/api/itinerary-costs/{itineraryCostId}/activate",
    {
      meta: { invalidates: ITINERARY_COSTS_INVALIDATES },
      onSuccess: () => {
        toast.success("Costo de itinerario activado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo activar el costo de itinerario",
        );
      },
    },
  );

  return {
    activateItineraryCostAsync: (itineraryCostId: string) =>
      mutation.mutateAsync({
        params: { path: { itineraryCostId } },
      }),
    isPending: mutation.isPending,
  };
}

export function useDeactivateItineraryCost() {
  const mutation = backend.useMutation(
    "post",
    "/api/itinerary-costs/{itineraryCostId}/deactivate",
    {
      meta: { invalidates: ITINERARY_COSTS_INVALIDATES },
      onSuccess: () => {
        toast.success("Costo de itinerario desactivado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(
          err?.message || "No se pudo desactivar el costo de itinerario",
        );
      },
    },
  );

  return {
    deactivateItineraryCostAsync: (itineraryCostId: string) =>
      mutation.mutateAsync({
        params: { path: { itineraryCostId } },
      }),
    isPending: mutation.isPending,
  };
}
