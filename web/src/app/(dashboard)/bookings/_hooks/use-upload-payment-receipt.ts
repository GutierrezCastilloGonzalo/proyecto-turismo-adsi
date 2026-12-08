"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { type FetchErrorResponse, fetchClient } from "@/lib/api";
import type { components } from "@/lib/api-types";

/**
 * Va con fetchClient crudo y no con backend.useMutation porque el cliente generado tipa el body
 * como JSON y no sabe armar un FormData — mismo motivo que la galería de tours. El header lo
 * resuelve enhancedFetch, que con FormData no fija Content-Type para que el navegador ponga el
 * boundary del multipart.
 */
export function useUploadPaymentReceipt() {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: async (input: { paymentId: string; file: File }) => {
      const body = new FormData();
      body.append("file", input.file);

      const { data } = await fetchClient.POST(
        "/api/payments/{paymentId}/receipt",
        {
          params: { path: { paymentId: input.paymentId } },
          body: body as unknown as { file?: string },
          bodySerializer: (value: unknown) => value as BodyInit,
        },
      );

      return data as components["schemas"]["PaymentResponse"];
    },
    onSuccess: () => {
      toast.success("Comprobante subido");
      // También la bandeja: ahí el aviso de "falta comprobante" tiene que desaparecer.
      for (const path of [
        "/api/bookings/{bookingId}/account",
        "/api/payments",
      ]) {
        void queryClient.invalidateQueries({ queryKey: ["get", path] });
      }
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      // El mensaje del servidor ya explica la causa cuando el archivo excede el tamaño o el tipo
      // no está aceptado; se muestra tal cual.
      toast.error(err?.message || "No se pudo subir el comprobante");
    },
  });

  return {
    uploadReceiptAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}
