"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";

import { backend, type FetchErrorResponse, fetchClient } from "@/lib/api";

import type { components } from "@/lib/api-types";

type PassengerDocumentResponse =
  components["schemas"]["PassengerDocumentResponse"];
type PassengerDocumentType = components["schemas"]["PassengerDocumentType"];

const DOCUMENTS_PATH = "/api/passengers/{passengerId}/documents" as const;

export function usePassengerDocuments(passengerId: string, enabled = true) {
  return backend.useQuery(
    "get",
    DOCUMENTS_PATH,
    { params: { path: { passengerId } } },
    { enabled: Boolean(passengerId) && enabled },
  );
}

type UploadInput = {
  file: File;
  documentType: PassengerDocumentType;
  documentNumber?: string | null;
  expirationDate?: string | null;
};

/**
 * Igual patrón que useUploadTourImage: FormData + fetchClient crudo, porque el
 * cliente generado tipa el body como JSON y no sabe armar multipart.
 */
export function useUploadPassengerDocument(passengerId: string) {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: async (input: UploadInput) => {
      const body = new FormData();
      body.append("file", input.file);
      body.append("documentType", input.documentType);
      if (input.documentNumber)
        body.append("documentNumber", input.documentNumber);
      if (input.expirationDate)
        body.append("expirationDate", input.expirationDate);

      const { data } = await fetchClient.POST(DOCUMENTS_PATH, {
        params: { path: { passengerId } },
        body: body as unknown as {
          file?: string;
          documentType?: PassengerDocumentType;
          documentNumber?: string;
          expirationDate?: string;
        },
        bodySerializer: (value: unknown) => value as BodyInit,
      });

      return data as PassengerDocumentResponse;
    },
    onSuccess: () => {
      toast.success("Documento subido");
      void queryClient.invalidateQueries({ queryKey: ["get", DOCUMENTS_PATH] });
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo subir el documento");
    },
  });

  return {
    uploadDocument: mutation.mutate,
    uploadDocumentAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}

export function useUpdatePassengerDocumentMetadata() {
  const mutation = backend.useMutation(
    "put",
    "/api/passengers/{passengerId}/documents/{documentId}",
    {
      meta: { invalidates: [DOCUMENTS_PATH] },
      onSuccess: () => toast.success("Documento actualizado"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo actualizar el documento");
      },
    },
  );

  return {
    updateMetadata: mutation.mutate,
    updateMetadataAsync: mutation.mutateAsync,
    isPending: mutation.isPending,
  };
}

export function useDeletePassengerDocument() {
  const mutation = backend.useMutation(
    "delete",
    "/api/passengers/{passengerId}/documents/{documentId}",
    {
      meta: { invalidates: [DOCUMENTS_PATH] },
      onSuccess: () => toast.success("Documento eliminado"),
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo eliminar el documento");
      },
    },
  );

  return {
    deleteDocument: mutation.mutate,
    isPending: mutation.isPending,
  };
}
