"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useAuthorization } from "@/hooks/use-authorization";

import { tourPermissions } from "../../_constants/tour-permissions";
import { useTourImages } from "../../_hooks/use-tour-images";
import { useTourItineraries } from "../../_hooks/use-tour-itineraries";
import {
  type ItineraryResponse,
  itineraryDayNumber,
} from "../../_types/itinerary";
import { DeleteItineraryDialog } from "./delete-itinerary-dialog";
import { ItineraryTimeline } from "./itinerary-timeline";

type ItinerariesTabProps = {
  tourId: string;
  /** Duración del tour: el itinerario no puede tener más días que esto. */
  days: number;
};

/**
 * Recorrido único con un renglón por día de duración. Las altas y ediciones ocurren
 * dentro de la tarjeta del día para mantener el contexto del recorrido.
 */
export function ItinerariesTab({ tourId, days }: ItinerariesTabProps) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );
  const canCreate = canAccessPermission(
    tourPermissions.create.resource,
    tourPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    tourPermissions.update.resource,
    tourPermissions.update.action,
  );
  const canDelete = canAccessPermission(
    tourPermissions.delete.resource,
    tourPermissions.delete.action,
  );

  const { data, isLoading, isError, refetch } = useTourItineraries(
    tourId,
    canView,
  );
  const { data: tourImages = [] } = useTourImages(tourId, canView);
  const [toDelete, setToDelete] = useState<ItineraryResponse | null>(null);
  const [selectedDay, setSelectedDay] = useState<number | null>(null);
  const clearSelectedDay = useCallback(() => setSelectedDay(null), []);
  const [editing, setEditing] = useState<ItineraryResponse | null>(null);
  const cancelEdit = useCallback(() => setEditing(null), []);

  // Sin permiso de vista la pestaña no se renderiza.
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
          No se pudo cargar el itinerario.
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

  const itineraries = data ?? [];
  const loadedDays = itineraries.map(itineraryDayNumber);
  // Si el día en edición ya no está (lo borraron), el panel vuelve al alta.
  const editingCurrent =
    editing && itineraries.some((it) => it.id === editing.id) ? editing : null;
  // El alta sólo aparece después de que el usuario elige explícitamente un hueco.
  const activeDay =
    selectedDay !== null && !loadedDays.includes(selectedDay)
      ? selectedDay
      : null;

  return (
    <div className="space-y-6">
      <div className="pb-2">
        <h3 className="text-sm font-medium text-foreground">
          Itinerario y Actividades
        </h3>
        <p className="text-xs text-muted-foreground">
          Programa cronológico del recorrido por días.
        </p>
      </div>

      <ItineraryTimeline
        tourId={tourId}
        days={days}
        itineraries={itineraries}
        allImages={tourImages}
        canCreate={canCreate}
        canUpdate={canUpdate}
        canDelete={canDelete}
        onDelete={setToDelete}
        onEdit={(itinerary) => {
          setSelectedDay(null);
          setEditing(itinerary);
        }}
        onRequestDay={(day) => {
          setEditing(null);
          setSelectedDay(day);
        }}
        editingId={editingCurrent?.id ?? null}
        activeDay={editingCurrent ? null : activeDay}
        onCancelEdit={cancelEdit}
        onCreated={clearSelectedDay}
      />

      <DeleteItineraryDialog
        tourId={tourId}
        itinerary={toDelete}
        open={toDelete !== null}
        onOpenChange={(open) => {
          if (!open) setToDelete(null);
        }}
      />
    </div>
  );
}
