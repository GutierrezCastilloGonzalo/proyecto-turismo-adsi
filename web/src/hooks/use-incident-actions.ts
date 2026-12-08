"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const INCIDENTS_PATH = "/api/incidents" as const;

type IncidentType = components["schemas"]["IncidentType"];

type CreateIncidentInput = {
  bookingId: string;
  departureId?: string | null;
  passengerId?: string | null;
  incidentType: IncidentType;
  description: string;
  incidentCost?: number | null;
  currency?: string | null;
  responsiblePerson?: string | null;
};

/** Usado tanto desde la ficha de una reserva como desde el detalle de una salida. */
export function useCreateIncident() {
  const mutation = backend.useMutation("post", INCIDENTS_PATH, {
    meta: { invalidates: [INCIDENTS_PATH] },
    onSuccess: () => toast.success("Incidencia reportada"),
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo reportar la incidencia");
    },
  });

  return {
    createIncident: (input: CreateIncidentInput) =>
      mutation.mutate({
        body: {
          bookingId: input.bookingId,
          departureId: input.departureId ?? null,
          passengerId: input.passengerId ?? null,
          incidentType: input.incidentType,
          description: input.description,
          incidentCost: input.incidentCost ?? null,
          currency: input.currency ?? null,
          responsiblePerson: input.responsiblePerson ?? null,
        },
      }),
    createIncidentAsync: (input: CreateIncidentInput) =>
      mutation.mutateAsync({
        body: {
          bookingId: input.bookingId,
          departureId: input.departureId ?? null,
          passengerId: input.passengerId ?? null,
          incidentType: input.incidentType,
          description: input.description,
          incidentCost: input.incidentCost ?? null,
          currency: input.currency ?? null,
          responsiblePerson: input.responsiblePerson ?? null,
        },
      }),
    isPending: mutation.isPending,
  };
}

type UpdateIncidentStatusInput = {
  id: string;
  status: string;
  actionTaken?: string | null;
  incidentCost?: number | null;
  currency?: string | null;
};

export function useUpdateIncidentStatus() {
  const mutation = backend.useMutation("patch", "/api/incidents/{id}/status", {
    meta: { invalidates: [INCIDENTS_PATH] },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo actualizar la incidencia");
    },
  });

  return {
    updateStatusAsync: ({
      id,
      status,
      actionTaken,
      incidentCost,
      currency,
    }: UpdateIncidentStatusInput) =>
      mutation.mutateAsync({
        params: { path: { id } },
        body: {
          status,
          actionTaken: actionTaken ?? null,
          incidentCost: incidentCost ?? null,
          currency: currency ?? null,
        },
      }),
    isPending: mutation.isPending,
  };
}
