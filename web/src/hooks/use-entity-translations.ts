"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useMemo } from "react";
import { toast } from "sonner";

import { backend, backendFetch, type FetchErrorResponse } from "@/lib/api";
import type { components } from "@/lib/api-types";
import {
  coverageFor,
  requireTranslatableConfig,
} from "@/lib/i18n/translatable-registry";

export type EntityTranslationDto =
  components["schemas"]["EntityTranslationResponse"];

export function entityTranslationsQueryKey(
  entityType: string,
  entityId: string,
) {
  return ["entity-translations", entityType, entityId] as const;
}

type UseEntityTranslationsOptions = {
  entityType: string;
  entityId: string | null | undefined;
  enabled?: boolean;
};

export function useEntityTranslations({
  entityType,
  entityId,
  enabled = true,
}: UseEntityTranslationsOptions) {
  const config = useMemo(
    () => requireTranslatableConfig(entityType),
    [entityType],
  );
  const queryClient = useQueryClient();
  const canFetch = Boolean(entityId) && enabled;

  const query = useQuery({
    queryKey: entityTranslationsQueryKey(entityType, entityId ?? ""),
    enabled: canFetch,
    queryFn: async () => {
      if (!entityId) return [] as EntityTranslationDto[];
      const { data, error } = await backendFetch.GET(
        "/api/entity-translations/by-entities",
        {
          params: {
            query: {
              EntityTypes: [entityType],
              EntityIds: [entityId],
              Locales: [...config.locales],
              Fields: config.fields.map((f) => f.field),
            },
          },
        },
      );
      if (error) throw error;
      return data ?? [];
    },
  });

  const translations = useMemo(() => query.data ?? [], [query.data]);

  const coverage = useMemo(
    () => coverageFor(translations, config),
    [translations, config],
  );

  const findRow = useCallback(
    (locale: string, field: string) =>
      translations.find(
        (t) =>
          t.locale === locale && t.field.toLowerCase() === field.toLowerCase(),
      ),
    [translations],
  );

  const invalidate = useCallback(() => {
    if (!entityId) return Promise.resolve();
    return queryClient.invalidateQueries({
      queryKey: entityTranslationsQueryKey(entityType, entityId),
    });
  }, [entityId, entityType, queryClient]);

  const createMutation = backend.useMutation(
    "post",
    "/api/entity-translations",
  );
  const updateMutation = backend.useMutation(
    "put",
    "/api/entity-translations/{id}",
  );
  const deleteMutation = backend.useMutation(
    "delete",
    "/api/entity-translations/{id}",
  );

  const upsertMutation = useMutation({
    mutationFn: async (input: {
      locale: string;
      values: Record<string, string>;
    }) => {
      if (!entityId) {
        throw new Error("Guarda primero para traducir");
      }

      const current =
        queryClient.getQueryData<EntityTranslationDto[]>(
          entityTranslationsQueryKey(entityType, entityId),
        ) ?? [];

      // Secuencial a propósito: son uno a tres campos y el orden determinista
      // hace legible cuál falló.
      for (const fieldDef of config.fields) {
        const value = (input.values[fieldDef.field] ?? "").trim();
        const existing = current.find(
          (t) => t.locale === input.locale && t.field === fieldDef.field,
        );

        if (!value) {
          if (existing) {
            await deleteMutation.mutateAsync({
              params: { path: { id: existing.id } },
            });
          }
          continue;
        }

        if (existing) {
          if (existing.value === value) continue;
          await updateMutation.mutateAsync({
            params: { path: { id: existing.id } },
            body: { value },
          });
        } else {
          await createMutation.mutateAsync({
            body: {
              entityType,
              entityId,
              locale: input.locale,
              field: fieldDef.field,
              value,
            },
          });
        }
      }
    },
    onSuccess: async () => {
      await invalidate();
      toast.success("Traducciones guardadas");
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudieron guardar las traducciones");
    },
  });

  return {
    config,
    translations,
    coverage,
    findRow,
    isLoading: query.isLoading,
    isFetching: query.isFetching,
    isError: query.isError,
    refetch: query.refetch,
    upsertLocale: upsertMutation.mutateAsync,
    isSaving: upsertMutation.isPending,
  };
}
