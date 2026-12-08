"use client";

import { useCallback } from "react";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

const VARIANTS_PATH = "/api/tours/{tourId}/variants";
const TIERS_PATH = "/api/tours/{tourId}/variants/{variantId}/tiers";
const TIER_PATH = "/api/tours/{tourId}/variants/{variantId}/tiers/{tierId}";

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useTourVariants(tourId: string, enabled = true) {
  return backend.useQuery(
    "get",
    VARIANTS_PATH,
    { params: { path: { tourId } } },
    { enabled: Boolean(tourId) && enabled },
  );
}

/**
 * Materializar a mano sólo hace falta para poder ponerle precios por grupo: al
 * vender, la variante nace sola. Sin toast propio: en la UI es un paso
 * invisible previo a guardar el primer precio por grupo.
 */
export function useCreateTourVariant(tourId: string) {
  const mutation = backend.useMutation("post", VARIANTS_PATH, {
    meta: { invalidates: [VARIANTS_PATH] },
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo guardar la combinación")),
  });

  return {
    createAsync: (tourAttributeValueIds: string[]) =>
      mutation.mutateAsync({
        params: { path: { tourId } },
        body: { tourAttributeValueIds },
      }),
    isPending: mutation.isPending,
  };
}

/**
 * Cotizar es de sólo lectura: no materializa la combinación.
 *
 * `quoteAsync` está memoizado a propósito: sin el `useCallback`, cada render
 * de quien use este hook recibía una función nueva, y como el consumidor
 * (BookingItemDialog) la mete en el array de deps de un `useEffect` que a su
 * vez actualiza el estado de esta mutación, terminaba en un loop infinito —
 * cotiza → cambia `data` → re-render → nueva `quoteAsync` → el effect la ve
 * distinta → vuelve a cotizar. `mutation.mutateAsync` de TanStack Query ya es
 * estable entre renders, así que memoizar el wrapper alcanza para cortarlo.
 */
export function useQuoteTourVariant(tourId: string) {
  const mutation = backend.useMutation(
    "post",
    "/api/tours/{tourId}/variants/quote",
    {
      // Sin toast: el error se muestra inline en el diálogo (un toast quedaría
      // tapado por el overlay del modal).
    },
  );
  const { mutateAsync } = mutation;

  const quoteAsync = useCallback(
    (body: components["schemas"]["CalculateVariantPriceRequest"]) =>
      mutateAsync({ params: { path: { tourId } }, body }),
    [mutateAsync, tourId],
  );

  return {
    quoteAsync,
    isPending: mutation.isPending,
    data: mutation.data,
    error: mutation.error,
    reset: mutation.reset,
  };
}

export function useCreateVariantPriceTier(tourId: string) {
  const mutation = backend.useMutation("post", TIERS_PATH, {
    meta: { invalidates: [VARIANTS_PATH] },
    onSuccess: () => toast.success("Precio por grupo agregado"),
    onError: (error) =>
      toast.error(
        errorMessage(error, "No se pudo agregar el precio por grupo"),
      ),
  });

  return {
    createAsync: (
      variantId: string,
      body: components["schemas"]["CreateVariantPriceTierRequest"],
    ) =>
      mutation.mutateAsync({ params: { path: { tourId, variantId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateVariantPriceTier(tourId: string) {
  const mutation = backend.useMutation("put", TIER_PATH, {
    meta: { invalidates: [VARIANTS_PATH] },
    onSuccess: () => toast.success("Precio por grupo actualizado"),
    onError: (error) =>
      toast.error(
        errorMessage(error, "No se pudo actualizar el precio por grupo"),
      ),
  });

  return {
    updateAsync: (
      variantId: string,
      tierId: string,
      body: components["schemas"]["UpdateVariantPriceTierRequest"],
    ) =>
      mutation.mutateAsync({
        params: { path: { tourId, variantId, tierId } },
        body,
      }),
    isPending: mutation.isPending,
  };
}

export function useDeleteVariantPriceTier(tourId: string) {
  const mutation = backend.useMutation("delete", TIER_PATH, {
    meta: { invalidates: [VARIANTS_PATH] },
    onSuccess: () => toast.success("Precio por grupo eliminado"),
    onError: (error) =>
      toast.error(
        errorMessage(error, "No se pudo eliminar el precio por grupo"),
      ),
  });

  return {
    deleteAsync: (variantId: string, tierId: string) =>
      mutation.mutateAsync({ params: { path: { tourId, variantId, tierId } } }),
    isPending: mutation.isPending,
  };
}
