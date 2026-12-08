"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

type CreateValueBody =
  components["schemas"]["CreateVariantAttributeValueRequest"];
type UpdateValueBody =
  components["schemas"]["UpdateVariantAttributeValueRequest"];

const VALUES_PATH = "/api/variant-attributes/{attributeId}/values";

export { useVariantAttributeValuesCatalog as useVariantAttributeValues } from "@/hooks/use-variant-attribute-catalog";

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useCreateVariantAttributeValue(attributeId: string) {
  const mutation = backend.useMutation("post", VALUES_PATH, {
    meta: { invalidates: [VALUES_PATH] },
    onSuccess: () => toast.success("Valor agregado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo agregar el valor")),
  });

  return {
    createAsync: (body: CreateValueBody) =>
      mutation.mutateAsync({ params: { path: { attributeId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateVariantAttributeValue() {
  const mutation = backend.useMutation(
    "put",
    "/api/variant-attribute-values/{valueId}",
    {
      meta: { invalidates: [VALUES_PATH] },
      onSuccess: () => toast.success("Valor actualizado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo actualizar el valor")),
    },
  );

  return {
    updateAsync: (valueId: string, body: UpdateValueBody) =>
      mutation.mutateAsync({ params: { path: { valueId } }, body }),
    isPending: mutation.isPending,
  };
}

export function useToggleVariantAttributeValue() {
  const deactivate = backend.useMutation(
    "patch",
    "/api/variant-attribute-values/{valueId}/deactivate",
    {
      meta: { invalidates: [VALUES_PATH] },
      onSuccess: () => toast.success("Valor archivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo archivar el valor")),
    },
  );

  const activate = backend.useMutation(
    "patch",
    "/api/variant-attribute-values/{valueId}/activate",
    {
      meta: { invalidates: [VALUES_PATH] },
      onSuccess: () => toast.success("Valor reactivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo reactivar el valor")),
    },
  );

  return {
    deactivateAsync: (valueId: string) =>
      deactivate.mutateAsync({ params: { path: { valueId } } }),
    activateAsync: (valueId: string) =>
      activate.mutateAsync({ params: { path: { valueId } } }),
    isPending: deactivate.isPending || activate.isPending,
  };
}
