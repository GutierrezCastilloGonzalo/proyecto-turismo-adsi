"use client";

import { useMemo } from "react";
import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

import type { PickerItem } from "../_types/tour-link";

const PAGE_SIZE = 20;

export type CatalogKind =
  | "services"
  | "recommendations"
  | "categories"
  | "destinations"
  | "tags";

/**
 * Busca en el catálogo maestro excluyendo lo ya elegido.
 *
 * `ExcludeIds` va al servidor y no se filtra en el cliente: la respuesta viene
 * paginada, así que descartar acá dejaría huecos en la página (pedir 20 y tirar 8
 * muestra 12) en lugar de traer 20 candidatos reales.
 *
 * Las dos queries se declaran siempre y se apagan con `enabled` porque el orden
 * de los hooks no puede depender de `kind`.
 */
export function useCatalogSearch(
  kind: CatalogKind,
  search: string,
  excludeIds: string[],
  enabled: boolean,
) {
  const query = {
    Page: 1,
    PageSize: PAGE_SIZE,
    Search: search.trim() || undefined,
    IsActive: true,
    IncludeInactive: false,
    ExcludeIds: excludeIds.length > 0 ? excludeIds : undefined,
  };

  const services = backend.useQuery(
    "get",
    "/api/services",
    { params: { query } },
    { enabled: enabled && kind === "services" },
  );

  const recommendations = backend.useQuery(
    "get",
    "/api/recommendations",
    { params: { query } },
    { enabled: enabled && kind === "recommendations" },
  );

  const categories = backend.useQuery(
    "get",
    "/api/tour-categories",
    { params: { query } },
    { enabled: enabled && kind === "categories" },
  );

  const destinations = backend.useQuery(
    "get",
    "/api/destinations",
    { params: { query } },
    { enabled: enabled && kind === "destinations" },
  );

  const tags = backend.useQuery(
    "get",
    "/api/tags",
    { params: { query } },
    { enabled: enabled && kind === "tags" },
  );

  const byKind = {
    services,
    recommendations,
    categories,
    destinations,
    tags,
  };

  const active = byKind[kind];

  const items = useMemo<PickerItem[]>(
    () =>
      (active.data?.items ?? []).map((item) => ({
        id: item.id,
        name: item.name,
      })),
    [active.data],
  );

  return {
    items,
    isLoading: active.isLoading,
    isFetching: active.isFetching,
    isError: active.isError,
  };
}

/**
 * Alta rápida en el catálogo maestro desde el picker, sin navegar a /services o
 * /recommendations: el operador arma el tour y "crea al vuelo", pero por debajo
 * sigue siendo un alta real en catalog.services / catalog.recommendations (con su
 * fila en i18n), reutilizable después por cualquier otro tour o costo/tarifa.
 */
export function useCatalogCreate(kind: CatalogKind) {
  const createService = backend.useMutation("post", "/api/services", {
    meta: { invalidates: ["/api/services"] },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el servicio");
    },
  });

  const createRecommendation = backend.useMutation(
    "post",
    "/api/recommendations",
    {
      meta: { invalidates: ["/api/recommendations"] },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo crear la recomendación");
      },
    },
  );

  const createCategory = backend.useMutation("post", "/api/tour-categories", {
    meta: { invalidates: ["/api/tour-categories"] },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear la categoría");
    },
  });

  const createDestination = backend.useMutation("post", "/api/destinations", {
    meta: { invalidates: ["/api/destinations"] },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el destino");
    },
  });

  const createTag = backend.useMutation("post", "/api/tags", {
    meta: { invalidates: ["/api/tags"] },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo crear el tag");
    },
  });

  const byKind = {
    services: createService,
    recommendations: createRecommendation,
    categories: createCategory,
    destinations: createDestination,
    tags: createTag,
  };

  const active = byKind[kind];

  async function createAsync(name: string): Promise<PickerItem> {
    const response = await active.mutateAsync({ body: { name } });
    return { id: response.id, name: response.name };
  }

  return { createAsync, isPending: active.isPending };
}
