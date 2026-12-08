"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type BookingRecommendationResponse =
  components["schemas"]["BookingRecommendationResponse"];
export type CreateBookingRecommendationRequest =
  components["schemas"]["CreateBookingRecommendationRequest"];
export type UpdateBookingRecommendationRequest =
  components["schemas"]["UpdateBookingRecommendationRequest"];

const RECOMMENDATIONS_PATH = "/api/bookings/{bookingId}/recommendations";

const INVALIDATES = [RECOMMENDATIONS_PATH] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useBookingRecommendations(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    RECOMMENDATIONS_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

export function useCreateBookingRecommendation(bookingId: string) {
  const mutation = backend.useMutation("post", RECOMMENDATIONS_PATH, {
    meta: { invalidates: INVALIDATES },
    onSuccess: () => toast.success("Recomendación agregada"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo agregar la recomendación")),
  });
  return {
    createAsync: (body: CreateBookingRecommendationRequest) =>
      mutation.mutateAsync({ params: { path: { bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingRecommendation(bookingId: string) {
  const mutation = backend.useMutation(
    "put",
    `${RECOMMENDATIONS_PATH}/{recommendationLineId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Recomendación guardada"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo guardar la recomendación")),
    },
  );
  return {
    updateAsync: (
      recommendationLineId: string,
      body: UpdateBookingRecommendationRequest,
    ) =>
      mutation.mutateAsync({
        params: { path: { bookingId, recommendationLineId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteBookingRecommendation(bookingId: string) {
  const mutation = backend.useMutation(
    "delete",
    `${RECOMMENDATIONS_PATH}/{recommendationLineId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Recomendación eliminada"),
      onError: (error) =>
        toast.error(
          errorMessage(error, "No se pudo eliminar la recomendación"),
        ),
    },
  );
  return {
    deleteAsync: (recommendationLineId: string) =>
      mutation.mutateAsync({
        params: { path: { bookingId, recommendationLineId } },
      }),
    isPending: mutation.isPending,
  };
}

export function useReorderBookingRecommendations(bookingId: string) {
  const mutation = backend.useMutation("put", `${RECOMMENDATIONS_PATH}/order`, {
    meta: { invalidates: INVALIDATES },
    onError: (error) =>
      toast.error(
        errorMessage(error, "No se pudieron reordenar las recomendaciones"),
      ),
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
