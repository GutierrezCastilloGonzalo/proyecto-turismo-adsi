"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const LINES_PATH = "/api/tours/{tourId}/attribute-lines";
const LINE_PATH = "/api/tours/{tourId}/attribute-lines/{lineId}";
const VALUES_PATH = "/api/tours/{tourId}/attribute-lines/{lineId}/values";
const VALUE_PATH =
  "/api/tours/{tourId}/attribute-lines/{lineId}/values/{valueId}";

/** Cambiar la configuración de ejes cambia qué combinaciones existen. */
const PRICING_INVALIDATES = [
  LINES_PATH,
  "/api/tours/{tourId}/variants",
] as const;

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useTourAttributeLines(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    LINES_PATH,
    { params: { path: { tourId } } },
    { enabled: Boolean(tourId) && enabled },
  );
}

export function useAddTourAttributeLine(tourId: string) {
  const mutation = backend.useMutation("post", LINES_PATH, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Eje agregado al tour"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo agregar el eje")),
  });

  return {
    addAsync: (body: components["schemas"]["AddTourAttributeLineRequest"]) =>
      mutation.mutateAsync({ params: { path: { tourId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateTourAttributeLine(tourId: string) {
  const mutation = backend.useMutation("put", LINE_PATH, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Eje actualizado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo actualizar el eje")),
  });

  return {
    updateAsync: (
      lineId: string,
      body: components["schemas"]["UpdateTourAttributeLineRequest"],
    ) => mutation.mutateAsync({ params: { path: { tourId, lineId } }, body }),
    isPending: mutation.isPending,
  };
}

/** Archiva el eje en este tour; las variantes ya vendidas lo conservan. */
export function useRemoveTourAttributeLine(tourId: string) {
  const mutation = backend.useMutation("delete", LINE_PATH, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Eje archivado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo archivar el eje")),
  });

  return {
    removeAsync: (lineId: string) =>
      mutation.mutateAsync({ params: { path: { tourId, lineId } } }),
    isPending: mutation.isPending,
  };
}

export function useEnableTourAttributeValue(tourId: string) {
  const mutation = backend.useMutation("post", VALUES_PATH, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Valor habilitado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo habilitar el valor")),
  });

  return {
    enableAsync: (
      lineId: string,
      body: components["schemas"]["EnableTourAttributeValueRequest"],
    ) => mutation.mutateAsync({ params: { path: { tourId, lineId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateTourAttributeValuePrice(tourId: string) {
  const mutation = backend.useMutation("put", `${VALUE_PATH}/price` as const, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Extra actualizado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo actualizar el extra")),
  });

  return {
    updatePriceAsync: (lineId: string, valueId: string, priceExtra: number) =>
      mutation.mutateAsync({
        params: { path: { tourId, lineId, valueId } },
        body: { priceExtra },
      }),
    isPending: mutation.isPending,
  };
}

export function useDisableTourAttributeValue(tourId: string) {
  const mutation = backend.useMutation("delete", VALUE_PATH, {
    meta: { invalidates: PRICING_INVALIDATES },
    onSuccess: () => toast.success("Valor deshabilitado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo deshabilitar el valor")),
  });

  return {
    disableAsync: (lineId: string, valueId: string) =>
      mutation.mutateAsync({ params: { path: { tourId, lineId, valueId } } }),
    isPending: mutation.isPending,
  };
}
