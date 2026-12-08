"use client";

import {
  closestCenter,
  DndContext,
  type DragEndEvent,
  KeyboardSensor,
  PointerSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import {
  arrayMove,
  rectSortingStrategy,
  SortableContext,
  sortableKeyboardCoordinates,
} from "@dnd-kit/sortable";
import { ImagesIcon } from "lucide-react";
import { useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { useAuthorization } from "@/hooks/use-authorization";

import { tourPermissions } from "../../_constants/tour-permissions";
import { useReorderTourImages } from "../../_hooks/use-reorder-tour-images";
import { useSetTourImageCover } from "../../_hooks/use-set-tour-image-cover";
import { useTourImages } from "../../_hooks/use-tour-images";
import { useTourItineraries } from "../../_hooks/use-tour-itineraries";
import { MAX_IMAGES_PER_TOUR } from "../../_schemas/tour-image-schema";
import {
  getImageItineraryIds,
  type TourImageResponse,
} from "../../_types/tour-image";
import { DeleteTourImageDialog } from "./delete-tour-image-dialog";
import { ImageAltDialog } from "./image-alt-dialog";
import { ImageDropzone, type UploadProgress } from "./image-dropzone";
import { SortableImageCard } from "./sortable-image-card";

type ImagesTabProps = {
  tourId: string;
};

export function ImagesTab({ tourId }: ImagesTabProps) {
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

  const { data, isLoading, isError, refetch } = useTourImages(tourId, canView);
  const { data: itineraries } = useTourItineraries(tourId, canView);
  const { setCover, isPending: isSettingCover } = useSetTourImageCover(tourId);
  const { reorderImages, isPending: isReordering } =
    useReorderTourImages(tourId);

  // Mientras cualquiera de las dos mutaciones está en curso se bloquean el
  // arrastre y el botón de portada: un segundo reordenamiento antes de que
  // el primero refresque el caché calcularía sobre el orden viejo y lo
  // pisaría, y un doble click en la estrella dispararía dos PUT de portada.
  const isMutatingImages = isSettingCover || isReordering;

  const [toDelete, setToDelete] = useState<TourImageResponse | null>(null);
  const [toEditAlt, setToEditAlt] = useState<TourImageResponse | null>(null);

  // El avance del lote vive acá y no en la zona de subida porque el estado
  // vacío también lo necesita: durante todo el lote el encabezado decía "este
  // tour todavía no tiene fotos" mientras las fotos estaban subiendo.
  const [uploadProgress, setUploadProgress] = useState<UploadProgress | null>(
    null,
  );

  // Se define acá, antes de los early returns, porque handleDragEnd y los
  // sensores la usan y los hooks no se pueden llamar condicionalmente.
  const images = data ?? [];

  const itineraryDayMap = useMemo(() => {
    const map = new Map<string, number>();
    if (itineraries) {
      for (const it of itineraries) {
        map.set(it.id, Number(it.dayNumber));
      }
    }
    return map;
  }, [itineraries]);

  // La distancia de activación evita que un click en los botones de la
  // tarjeta se interprete como el arranque de un arrastre.
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 8 } }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  );

  function handleDragEnd(event: DragEndEvent) {
    const { active, over } = event;
    if (!over || active.id === over.id) return;

    const oldIndex = images.findIndex((image) => image.id === active.id);
    const newIndex = images.findIndex((image) => image.id === over.id);
    if (oldIndex < 0 || newIndex < 0) return;

    // El backend exige el conjunto EXACTO del tour: se manda la lista
    // completa reordenada, nunca sólo la que se movió. Un subconjunto
    // devuelve 409.
    const ordered = arrayMove(images, oldIndex, newIndex).map(
      (image) => image.id,
    );
    reorderImages({
      params: { path: { tourId } },
      body: { imageIds: ordered },
    });
  }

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
          No se pudo cargar la galería.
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

  if (images.length === 0) {
    return (
      <Empty className="border">
        <EmptyHeader>
          <EmptyMedia variant="icon">
            <ImagesIcon />
          </EmptyMedia>
          <EmptyTitle>
            {uploadProgress
              ? "Subiendo las fotos del tour"
              : "Este tour todavía no tiene fotos"}
          </EmptyTitle>
          <EmptyDescription>
            {uploadProgress
              ? "Van a aparecer acá a medida que terminen de subir."
              : "Subí las imágenes del recorrido. La primera queda como portada."}
          </EmptyDescription>
        </EmptyHeader>
        {canCreate ? (
          <ImageDropzone tourId={tourId} onProgressChange={setUploadProgress} />
        ) : null}
      </Empty>
    );
  }

  return (
    <div className="space-y-4">
      {canCreate ? (
        <ImageDropzone
          tourId={tourId}
          atLimit={images.length >= MAX_IMAGES_PER_TOUR}
          onProgressChange={setUploadProgress}
        />
      ) : null}

      <DndContext
        sensors={sensors}
        collisionDetection={closestCenter}
        onDragEnd={handleDragEnd}
      >
        <SortableContext
          items={images.map((image) => image.id)}
          strategy={rectSortingStrategy}
        >
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
            {images.map((image) => {
              const dayNumbers = getImageItineraryIds(image)
                .map((id) => itineraryDayMap.get(id))
                .filter((d): d is number => d != null)
                .sort((a, b) => a - b);

              return (
                <SortableImageCard
                  key={image.id}
                  image={image}
                  itineraryDayNumbers={dayNumbers}
                  canUpdate={canUpdate}
                  canDelete={canDelete}
                  onSetCover={() =>
                    setCover({
                      params: { path: { tourId, imageId: image.id } },
                    })
                  }
                  onEditAlt={() => setToEditAlt(image)}
                  onDelete={() => setToDelete(image)}
                  disabled={isMutatingImages}
                />
              );
            })}
          </div>
        </SortableContext>
      </DndContext>

      <ImageAltDialog
        tourId={tourId}
        image={
          toEditAlt
            ? (images.find((i) => i.id === toEditAlt.id) ?? toEditAlt)
            : null
        }
        allImages={images}
        open={toEditAlt !== null}
        onOpenChange={(open) => {
          if (!open) setToEditAlt(null);
        }}
        canUpdate={canUpdate}
      />

      <DeleteTourImageDialog
        tourId={tourId}
        image={toDelete}
        open={toDelete !== null}
        onOpenChange={(open) => {
          if (!open) setToDelete(null);
        }}
      />
    </div>
  );
}
