"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type BookingServiceResponse =
  components["schemas"]["BookingServiceResponse"];
export type CreateBookingServiceRequest =
  components["schemas"]["CreateBookingServiceRequest"];
export type UpdateBookingServiceRequest =
  components["schemas"]["UpdateBookingServiceRequest"];

const SERVICES_PATH = "/api/bookings/{bookingId}/services";

const INVALIDATES = [SERVICES_PATH] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useBookingServices(bookingId: string, enabled = true) {
  return backend.useQuery(
    "get",
    SERVICES_PATH,
    { params: { path: { bookingId } } },
    { enabled: Boolean(bookingId) && enabled },
  );
}

export function useCreateBookingService(bookingId: string) {
  const mutation = backend.useMutation("post", SERVICES_PATH, {
    meta: { invalidates: INVALIDATES },
    onSuccess: () => toast.success("Servicio agregado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo agregar el servicio")),
  });
  return {
    createAsync: (body: CreateBookingServiceRequest) =>
      mutation.mutateAsync({ params: { path: { bookingId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateBookingService(bookingId: string) {
  const mutation = backend.useMutation(
    "put",
    `${SERVICES_PATH}/{serviceLineId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Servicio guardado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo guardar el servicio")),
    },
  );
  return {
    updateAsync: (serviceLineId: string, body: UpdateBookingServiceRequest) =>
      mutation.mutateAsync({
        params: { path: { bookingId, serviceLineId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteBookingService(bookingId: string) {
  const mutation = backend.useMutation(
    "delete",
    `${SERVICES_PATH}/{serviceLineId}`,
    {
      meta: { invalidates: INVALIDATES },
      onSuccess: () => toast.success("Servicio eliminado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo eliminar el servicio")),
    },
  );
  return {
    deleteAsync: (serviceLineId: string) =>
      mutation.mutateAsync({
        params: { path: { bookingId, serviceLineId } },
      }),
    isPending: mutation.isPending,
  };
}

export function useReorderBookingServices(bookingId: string) {
  const mutation = backend.useMutation("put", `${SERVICES_PATH}/order`, {
    meta: { invalidates: INVALIDATES },
    onError: (error) =>
      toast.error(
        errorMessage(error, "No se pudieron reordenar los servicios"),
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
