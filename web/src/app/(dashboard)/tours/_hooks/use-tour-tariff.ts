"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const TARIFF_PATH = "/api/tours/{tourId}/tariff";

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

/**
 * Un tour sin tarifario responde 404, que acá no es un fallo sino "todavía no
 * se configuró": la banda muestra el formulario vacío en vez de un error.
 */
export function useTourTariff(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    TARIFF_PATH,
    { params: { path: { tourId } } },
    { enabled: Boolean(tourId) && enabled, retry: false },
  );
}

/**
 * Sólo lectura: arma el desglose de "de dónde sale el precio por pasajero" sumando los costos
 * de itinerario PER_PERSON convertidos a la moneda elegida. No guarda nada — eso lo hace
 * useUpsertTourTariff cuando el admin confirma el resultado.
 */
export function useTourTariffBasePriceSuggestion(
  tourId: string,
  currencyId: string,
  asOfDate: string,
  enabled: boolean,
) {
  return backend.useQuery(
    "get",
    "/api/tours/{tourId}/tariff/base-price-suggestion",
    {
      params: {
        path: { tourId },
        query: { targetCurrencyId: currencyId, asOfDate },
      },
    },
    { enabled: enabled && Boolean(tourId && currencyId && asOfDate) },
  );
}

export function useUpsertTourTariff(tourId: string) {
  const mutation = backend.useMutation("put", TARIFF_PATH, {
    meta: { invalidates: [TARIFF_PATH] },
    onSuccess: () => toast.success("Tarifario guardado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo guardar el tarifario")),
  });

  return {
    upsertAsync: (body: components["schemas"]["UpsertTourTariffRequest"]) =>
      mutation.mutateAsync({ params: { path: { tourId } }, body }),
    isPending: mutation.isPending,
  };
}

/**
 * Copiar trae ejes, valores, variantes y tramos del tour origen, así que hay
 * que invalidar todo el tarifario y no sólo la cabecera.
 */
export function useCopyTourTariff(tourId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/tours/{tourId}/tariff/copy",
    {
      meta: {
        invalidates: [
          TARIFF_PATH,
          "/api/tours/{tourId}/attribute-lines",
          "/api/tours/{tourId}/variants",
        ],
      },
      onSuccess: () => toast.success("Tarifario copiado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo copiar el tarifario")),
    },
  );

  return {
    copyAsync: (body: components["schemas"]["CopyTourTariffRequest"]) =>
      mutation.mutateAsync({ params: { path: { tourId } }, body }),
    isPending: mutation.isPending,
  };
}

/**
 * Mutaciones de la sincronización acotada al tarifario (una moneda de los costos → la moneda
 * del cálculo). `notify` decide si avisan con toast: el diálogo de un par lo hace, el de
 * «Sincronizar todos» informa en su propia lista para no llenar la pantalla de avisos.
 */
function useRateSyncMutations(tourId: string, notify: boolean) {
  // Sin toast en el preview: el diálogo muestra el motivo (p. ej. "ninguna fuente tiene esta moneda").
  const preview = backend.useMutation(
    "post",
    "/api/tours/{tourId}/tariff/exchange-rates/sync/preview",
  );
  const apply = backend.useMutation(
    "post",
    "/api/tours/{tourId}/tariff/exchange-rates/sync",
    {
      meta: {
        invalidates: [
          "/api/tours/{tourId}/tariff/base-price-suggestion",
          "/api/pricing/exchange-rates",
        ],
      },
      onSuccess: notify
        ? () => toast.success("Tipo de cambio sincronizado")
        : undefined,
      onError: notify
        ? (error) =>
            toast.error(
              errorMessage(error, "No se pudo sincronizar el tipo de cambio"),
            )
        : undefined,
    },
  );

  return {
    previewAsync: (baseCurrencyCode: string, targetCurrencyCode: string) =>
      preview.mutateAsync({
        params: {
          path: { tourId },
          query: { baseCurrencyCode, targetCurrencyCode },
        },
      }),
    applyAsync: (
      body: components["schemas"]["ApplyTourTariffExchangeRateSyncRequest"],
    ) => apply.mutateAsync({ params: { path: { tourId } }, body }),
    errorMessage,
    isPreviewing: preview.isPending,
    isApplying: apply.isPending,
  };
}

/**
 * Sincroniza desde el tarifario la tasa de HOY de un par que el tour necesita (moneda de sus
 * costos → moneda del cálculo). Primero vista previa, luego aplicar con su fingerprint.
 */
export function useTourTariffRateSync(tourId: string) {
  const mutations = useRateSyncMutations(tourId, true);

  return {
    previewAsync: mutations.previewAsync,
    applyAsync: mutations.applyAsync,
    previewErrorMessage: (error: unknown) =>
      mutations.errorMessage(error, "No se pudo consultar el tipo de cambio."),
    isPreviewing: mutations.isPreviewing,
    isApplying: mutations.isApplying,
  };
}

/**
 * Igual que `useTourTariffRateSync`, pero para varios pares: sin toasts, porque el diálogo
 * muestra el estado de cada par y un resumen al final.
 */
export function useTourTariffRateSyncBatch(tourId: string) {
  const mutations = useRateSyncMutations(tourId, false);

  return {
    previewAsync: mutations.previewAsync,
    applyAsync: mutations.applyAsync,
    errorMessage: mutations.errorMessage,
  };
}
