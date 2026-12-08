"use client";

import { useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

import type { TourImageResponse } from "../_types/tour-image";

/** Prefijo de openapi-react-query: alcanza la galería con cualquier params. */
const IMAGES_QUERY_KEY = ["get", "/api/tours/{tourId}/images"] as const;

type ReorderContext = {
  previous: [readonly unknown[], TourImageResponse[] | undefined][];
};

/**
 * Reordena el caché según los ids pedidos. Devuelve la lista intacta si el
 * conjunto no coincide: el backend exige el conjunto exacto, así que una
 * diferencia significa que el caché quedó desalineado y adivinar el resultado
 * sería peor que esperar la respuesta.
 */
function sortByIds(
  images: TourImageResponse[],
  orderedIds: readonly string[],
): TourImageResponse[] {
  const byId = new Map(images.map((image) => [image.id, image]));
  const ordered = orderedIds
    .map((id) => byId.get(id))
    .filter((image): image is TourImageResponse => image !== undefined);

  if (ordered.length !== images.length) return images;

  return ordered.map((image, index) => ({ ...image, sortOrder: index }));
}

/**
 * El backend exige el conjunto EXACTO del tour: sin faltantes, sin ajenos y sin
 * repetidos. Un subconjunto devuelve 409, no un reordenamiento parcial.
 *
 * El nuevo orden se aplica al caché ANTES de que salga el PUT y se revierte si
 * el servidor lo rechaza. Sin eso la tarjeta soltada vuelve a su casilla y el
 * orden salta recién cuando terminan el PUT y el GET que lo seguía: en
 * localhost son ~50 ms, pero contra una API desplegada es medio segundo de
 * pantalla quieta sin ninguna señal de que algo está pasando.
 *
 * Y no se invalida: el PUT ya devuelve la lista ordenada, así que se siembra el
 * caché con ella. El GET que venía después no traía nada que la respuesta no
 * tuviera.
 */
export function useReorderTourImages(_tourId: string) {
  const queryClient = useQueryClient();

  const mutation = backend.useMutation(
    "put",
    "/api/tours/{tourId}/images/order",
    {
      onMutate: async (variables) => {
        // Un refetch en vuelo aterrizaría después y pisaría el orden optimista
        // con el que el servidor todavía no sabe que cambió.
        await queryClient.cancelQueries({ queryKey: IMAGES_QUERY_KEY });

        const previous = queryClient.getQueriesData<TourImageResponse[]>({
          queryKey: IMAGES_QUERY_KEY,
        });

        const orderedIds = variables.body?.imageIds ?? [];
        queryClient.setQueriesData<TourImageResponse[]>(
          { queryKey: IMAGES_QUERY_KEY },
          (images) => (images ? sortByIds(images, orderedIds) : images),
        );

        return { previous } satisfies ReorderContext;
      },
      onSuccess: (data) => {
        queryClient.setQueriesData<TourImageResponse[]>(
          { queryKey: IMAGES_QUERY_KEY },
          data,
        );
        toast.success("Orden actualizado");
      },
      onError: (error, _variables, context) => {
        // El orden optimista era una apuesta y el servidor la rechazó: se
        // restaura la foto del caché de antes del arrastre.
        const previous = (context as ReorderContext | undefined)?.previous;
        for (const [key, images] of previous ?? [])
          queryClient.setQueryData(key, images);

        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo guardar el orden");
      },
    },
  );

  return {
    reorderImages: mutation.mutate,
    reorderImagesAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
