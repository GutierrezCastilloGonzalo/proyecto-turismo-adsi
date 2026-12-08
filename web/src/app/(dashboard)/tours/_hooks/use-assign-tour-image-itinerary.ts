"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { AssignTourImageItineraryPayload } from "../_types/tour-image";

export function useAssignTourImageItinerary(tourId: string) {
  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/images/{imageId}/itinerary",
    {
      meta: {
        invalidates: ["/api/tours/{tourId}/images"],
      },
      onSuccess: () => {
        toast.success("Día de itinerario actualizado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo asignar el día");
      },
    },
  );

  function normalizeBody(payload: AssignTourImageItineraryPayload) {
    let ids: string[] = [];
    if (payload === null || payload === undefined) {
      ids = [];
    } else if (typeof payload === "string") {
      ids = [payload];
    } else if (Array.isArray(payload)) {
      ids = payload;
    } else if (typeof payload === "object") {
      if (Array.isArray(payload.itineraryIds)) {
        ids = payload.itineraryIds;
      } else if (payload.itineraryId) {
        ids = [payload.itineraryId];
      }
    }

    const distinct = Array.from(new Set(ids.filter(Boolean)));
    return {
      itineraryId: distinct.length > 0 ? distinct[0] : null,
      itineraryIds: distinct,
    };
  }

  return {
    assignItinerary: (
      imageId: string,
      payload: AssignTourImageItineraryPayload,
    ) =>
      mutation.mutate({
        params: { path: { tourId, imageId } },
        body: normalizeBody(payload),
      }),
    assignItineraryAsync: (
      imageId: string,
      payload: AssignTourImageItineraryPayload,
    ) =>
      mutation.mutateAsync({
        params: { path: { tourId, imageId } },
        body: normalizeBody(payload),
      }),
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
