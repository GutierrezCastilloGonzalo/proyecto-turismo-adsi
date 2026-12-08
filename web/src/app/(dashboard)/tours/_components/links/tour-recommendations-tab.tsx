"use client";

import { useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useAuthorization } from "@/hooks/use-authorization";

import { recommendationPermissions } from "../../../recommendations/_constants/recommendation-permissions";
import { tourPermissions } from "../../_constants/tour-permissions";
import {
  useSetTourRecommendations,
  useTourRecommendations,
} from "../../_hooks/use-tour-recommendations";
import type {
  PickerItem,
  TourRecommendationResponse,
} from "../../_types/tour-link";
import { useRegisterUnsavedChanges } from "../unsaved-changes-guard";
import { CatalogPickerColumn } from "./catalog-picker-column";

type TourRecommendationsTabProps = {
  tourId: string;
};

/** Firma estable del conjunto, para comparar pantalla contra servidor. */
function recommendationsKey(items: TourRecommendationResponse[]): string {
  return items
    .map((item) => item.recommendationId)
    .sort()
    .join("|");
}

export function TourRecommendationsTab({
  tourId,
}: TourRecommendationsTabProps) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );
  const canUpdate = canAccessPermission(
    tourPermissions.update.resource,
    tourPermissions.update.action,
  );
  const canCreateRecommendation = canAccessPermission(
    recommendationPermissions.create.resource,
    recommendationPermissions.create.action,
  );

  const { data, isLoading, isError, refetch } = useTourRecommendations(
    tourId,
    canView,
  );
  const { setRecommendations, isPending } = useSetTourRecommendations(tourId);

  /** null = no se tocó nada todavía y se muestra tal cual vino del servidor. */
  const [draft, setDraft] = useState<TourRecommendationResponse[] | null>(null);

  const serverItems = useMemo(() => data ?? [], [data]);
  const items = draft ?? serverItems;

  const isDirty =
    draft !== null &&
    recommendationsKey(draft) !== recommendationsKey(serverItems);

  const changeCount = useMemo(() => {
    const before = new Set(serverItems.map((item) => item.recommendationId));
    const after = new Set(items.map((item) => item.recommendationId));
    let count = 0;
    for (const id of after) if (!before.has(id)) count += 1;
    for (const id of before) if (!after.has(id)) count += 1;
    return count;
  }, [serverItems, items]);

  useRegisterUnsavedChanges("recomendaciones", isDirty);

  if (!canView) return null;

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-16">
        <Spinner className="size-6" />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="rounded-xl border border-dashed p-8 text-center">
        <p className="text-sm text-muted-foreground">
          No se pudieron cargar las recomendaciones.
        </p>
        <Button
          type="button"
          variant="outline"
          className="mt-3"
          onClick={() => {
            void refetch();
          }}
        >
          Reintentar
        </Button>
      </div>
    );
  }

  const excludeIds = items.map((item) => item.recommendationId);

  function add(item: PickerItem) {
    setDraft([...items, { recommendationId: item.id, name: item.name }]);
  }

  function remove(recommendationId: string) {
    setDraft(
      items.filter((item) => item.recommendationId !== recommendationId),
    );
  }

  function save() {
    setRecommendations(
      {
        params: { path: { tourId } },
        body: {
          recommendationIds: items.map((item) => item.recommendationId),
        },
      },
      {
        // Volver a null deja mandar la respuesta del GET, con los nombres resueltos.
        onSuccess: () => setDraft(null),
      },
    );
  }

  const disabled = !canUpdate || isPending;

  return (
    <div className="space-y-4">
      <div className="max-w-xl">
        {/* Una sola columna y sin flecha: el vínculo no tiene datos propios. */}
        <CatalogPickerColumn
          title="Recomendaciones"
          description="Qué llevar, qué tener en cuenta antes de salir."
          catalog="recommendations"
          items={items.map((item) => ({
            id: item.recommendationId,
            name: item.name,
          }))}
          excludeIds={excludeIds}
          emptyLabel="Este tour todavía no tiene recomendaciones."
          searchPlaceholder="Buscar una recomendación…"
          disabled={disabled}
          canCreate={canCreateRecommendation}
          onAdd={add}
          onRemove={remove}
        />
      </div>

      {isDirty ? (
        <div className="flex max-w-xl flex-wrap items-center gap-2 rounded-2xl border border-brand-border bg-card px-5 py-4">
          <p className="text-sm text-muted-foreground">
            {changeCount === 1
              ? "1 cambio sin guardar"
              : `${changeCount} cambios sin guardar`}
          </p>
          <div className="flex flex-wrap gap-2 sm:ml-auto">
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={() => setDraft(null)}
            >
              Descartar
            </Button>
            <Button type="button" disabled={disabled} onClick={save}>
              Guardar
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  );
}
