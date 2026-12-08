"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { type FetchErrorResponse, fetchClient } from "@/lib/api";

import type { TourImageResponse } from "../_types/tour-image";
import { TOUR_READINESS_PATH } from "./tour-derived-paths";

/**
 * El upload va con useMutation de react-query y fetchClient crudo en vez de
 * backend.useMutation: el cliente generado tipa el body como JSON y no sabe
 * armar un FormData. El header lo resuelve enhancedFetch, que con FormData no
 * fija Content-Type para que el navegador ponga el boundary del multipart.
 */
export function useUploadTourImage(tourId: string) {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: async (input: {
      file: File;
      altText?: string | null;
      itineraryId?: string | null;
    }) => {
      const body = new FormData();
      body.append("file", input.file);
      if (input.altText) body.append("altText", input.altText);
      if (input.itineraryId) body.append("itineraryId", input.itineraryId);

      const { data } = await fetchClient.POST("/api/tours/{tourId}/images", {
        params: { path: { tourId } },
        // FormData no se puede tipar contra el body generado (openapi-fetch
        // lo tipa como JSON), así que el cast sigue haciendo falta. Nombrar
        // los dos campos que declara el contrato ("file"/"altText", ambos
        // opcionales en el esquema) en vez de castear a never hace que un
        // campo nuevo obligatorio o un cambio de tipo en un campo existente
        // rompan tsc; como los dos son opcionales hoy, no detecta un simple
        // renombre de campo (verificado: cambiar "file" acá no rompe tsc).
        body: body as unknown as { file?: string; altText?: string },
        bodySerializer: (value: unknown) => value as BodyInit,
      });

      return data as TourImageResponse;
    },
    onSuccess: () => {
      toast.success("Imagen subida correctamente");
      void queryClient.invalidateQueries({
        queryKey: ["get", "/api/tours/{tourId}/images"],
      });
      void queryClient.invalidateQueries({
        queryKey: ["get", TOUR_READINESS_PATH],
      });
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      // El 409 trae un mensaje del servidor que ya explica la causa (tope de
      // imágenes del tour, o tour archivado): se muestra igual que cualquier
      // otro error, sin tratamiento especial.
      toast.error(err?.message || "No se pudo subir la imagen");
    },
  });

  return {
    uploadImage: mutation.mutate,
    uploadImageAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
    error: mutation.error,
  };
}
