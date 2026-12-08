"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";

type CreateAttributeBody =
  components["schemas"]["CreateVariantAttributeRequest"];
type UpdateAttributeBody =
  components["schemas"]["UpdateVariantAttributeRequest"];

export { useVariantAttributesCatalog as useVariantAttributes } from "@/hooks/use-variant-attribute-catalog";

function errorMessage(error: unknown, fallback: string) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || fallback;
}

export function useCreateVariantAttribute() {
  const mutation = backend.useMutation("post", "/api/variant-attributes", {
    meta: { invalidates: ["/api/variant-attributes"] },
    onSuccess: () => toast.success("Eje creado"),
    onError: (error) =>
      toast.error(errorMessage(error, "No se pudo crear el eje")),
  });

  return {
    createAsync: (body: CreateAttributeBody) => mutation.mutateAsync({ body }),
    isPending: mutation.isPending,
  };
}

export function useUpdateVariantAttribute() {
  const mutation = backend.useMutation(
    "put",
    "/api/variant-attributes/{attributeId}",
    {
      meta: { invalidates: ["/api/variant-attributes"] },
      onSuccess: () => toast.success("Eje actualizado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo actualizar el eje")),
    },
  );

  return {
    updateAsync: (attributeId: string, body: UpdateAttributeBody) =>
      mutation.mutateAsync({ params: { path: { attributeId } }, body }),
    isPending: mutation.isPending,
  };
}

/**
 * Archivar no borra: un eje archivado sigue sosteniendo las variantes ya
 * vendidas, sólo deja de ofrecerse para configuraciones nuevas.
 */
export function useToggleVariantAttribute() {
  const deactivate = backend.useMutation(
    "patch",
    "/api/variant-attributes/{attributeId}/deactivate",
    {
      meta: { invalidates: ["/api/variant-attributes"] },
      onSuccess: () => toast.success("Eje archivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo archivar el eje")),
    },
  );

  const activate = backend.useMutation(
    "patch",
    "/api/variant-attributes/{attributeId}/activate",
    {
      meta: { invalidates: ["/api/variant-attributes"] },
      onSuccess: () => toast.success("Eje reactivado"),
      onError: (error) =>
        toast.error(errorMessage(error, "No se pudo reactivar el eje")),
    },
  );

  return {
    deactivateAsync: (attributeId: string) =>
      deactivate.mutateAsync({ params: { path: { attributeId } } }),
    activateAsync: (attributeId: string) =>
      activate.mutateAsync({ params: { path: { attributeId } } }),
    isPending: deactivate.isPending || activate.isPending,
  };
}
