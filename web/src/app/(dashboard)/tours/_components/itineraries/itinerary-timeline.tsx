"use client";

import {
  ImageIcon,
  MapPinIcon,
  PencilIcon,
  PlusIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { useMemo, useState } from "react";

import { RichTextRenderer } from "@/components/rich-content/rich-text-renderer";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

import { useAssignTourImageItinerary } from "../../_hooks/use-assign-tour-image-itinerary";
import {
  type ItineraryResponse,
  itineraryDayNumber,
  itineraryDisplayTitle,
} from "../../_types/itinerary";
import {
  getImageItineraryIds,
  type TourImageResponse,
} from "../../_types/tour-image";
import { ItineraryComposer } from "./itinerary-composer";
import { ManageDayPhotosDialog } from "./manage-day-photos-dialog";

type Props = {
  tourId: string;
  days: number;
  itineraries: ItineraryResponse[];
  allImages?: TourImageResponse[];
  canUpdate: boolean;
  canDelete: boolean;
  canCreate: boolean;
  onDelete: (itinerary: ItineraryResponse) => void;
  onEdit: (itinerary: ItineraryResponse) => void;
  onRequestDay: (day: number) => void;
  /** Día en edición: su tarjeta se resalta. */
  editingId: string | null;
  /** Hueco que está en modo creación: se resalta. */
  activeDay: number | null;
  onCancelEdit: () => void;
  onCreated: () => void;
};

type Stop =
  | { day: number; kind: "loaded"; itinerary: ItineraryResponse }
  | { day: number; kind: "missing" };

/**
 * Un renglón por día de duración, esté cargado o no: los huecos se ven como paradas
 * punteadas con "Cargar este día", en vez de una lista que salta del 2 al 4.
 */
function buildStops(itineraries: ItineraryResponse[], days: number): Stop[] {
  const byDay = new Map(itineraries.map((it) => [itineraryDayNumber(it), it]));
  const stops: Stop[] = [];
  const total = Math.max(days, ...byDay.keys());
  for (let day = 1; day <= total; day++) {
    const itinerary = byDay.get(day);
    stops.push(
      itinerary ? { day, kind: "loaded", itinerary } : { day, kind: "missing" },
    );
  }
  return stops;
}

export function ItineraryTimeline({
  tourId,
  days,
  itineraries,
  allImages = [],
  canUpdate,
  canDelete,
  canCreate,
  onDelete,
  onEdit,
  onRequestDay,
  editingId,
  activeDay,
  onCancelEdit,
  onCreated,
}: Props) {
  const stops = buildStops(itineraries, days);
  const loaded = itineraries.length;

  const [managingPhotos, setManagingPhotos] = useState<{
    itinerary: ItineraryResponse;
    initialImage?: TourImageResponse | null;
  } | null>(null);

  const imagesByItinerary = useMemo(() => {
    const map = new Map<string, TourImageResponse[]>();
    for (const img of allImages) {
      const dayIds = getImageItineraryIds(img);
      for (const dayId of dayIds) {
        const list = map.get(dayId) ?? [];
        list.push(img);
        map.set(dayId, list);
      }
    }
    return map;
  }, [allImages]);

  return (
    <section>
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h3 className="font-heading text-2xl font-semibold">Tu recorrido</h3>
        <span className="font-mono text-xs text-muted-foreground tabular-nums">
          {loaded}/{days} días
        </span>
      </div>

      <ol className="mt-4">
        {stops.map((stop, index) => {
          const isLast = index === stops.length - 1;
          const isLoaded = stop.kind === "loaded";
          // Un día por encima de la duración (quedó de cuando el tour duraba más): se muestra
          // para que se pueda borrar, pero marcado.
          const isOverflow = stop.day > days;
          return (
            <li
              key={stop.day}
              className="grid grid-cols-[2.75rem_1.25rem_minmax(0,1fr)] gap-x-2 pb-5 sm:grid-cols-[3.5rem_1.5rem_minmax(0,1fr)] sm:gap-x-3 sm:pb-6"
            >
              {/* Número de día, grande. */}
              <div className="text-right">
                <span className="block text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
                  Día
                </span>
                <span
                  className={cn(
                    "block font-heading text-3xl leading-none font-semibold tabular-nums sm:text-4xl",
                    isLoaded ? "text-foreground" : "text-muted-foreground/60",
                  )}
                >
                  {String(stop.day).padStart(2, "0")}
                </span>
              </div>

              {/* Sendero: el pin del día y la línea hasta el siguiente — sólida si el
                  día está cargado, punteada si falta. */}
              <div className="relative flex justify-center">
                <MapPinIcon
                  aria-hidden
                  className={cn(
                    "relative z-10 mt-2.5 size-5 shrink-0",
                    isLoaded ? "text-primary" : "text-muted-foreground/50",
                  )}
                  fill={isLoaded ? "currentColor" : "none"}
                  strokeWidth={isLoaded ? 1.5 : 1.75}
                />
                {isLast ? null : (
                  <span
                    aria-hidden
                    className={cn(
                      "absolute top-7 -bottom-5 w-px sm:-bottom-6",
                      isLoaded
                        ? "bg-primary/50"
                        : "border-l border-dashed border-muted-foreground/40",
                    )}
                  />
                )}
              </div>

              {isLoaded && editingId === stop.itinerary.id ? (
                <ItineraryComposer
                  tourId={tourId}
                  days={days}
                  day={null}
                  editing={stop.itinerary}
                  onCancelEdit={onCancelEdit}
                  onCreated={onCreated}
                />
              ) : isLoaded ? (
                <LoadedStop
                  tourId={tourId}
                  itinerary={stop.itinerary}
                  isOverflow={isOverflow}
                  isEditing={editingId === stop.itinerary.id}
                  canUpdate={canUpdate}
                  canDelete={canDelete}
                  dayImages={imagesByItinerary.get(stop.itinerary.id) ?? []}
                  onEdit={() => onEdit(stop.itinerary)}
                  onDelete={() => onDelete(stop.itinerary)}
                  onManagePhotos={(initialImg) =>
                    setManagingPhotos({
                      itinerary: stop.itinerary,
                      initialImage: initialImg,
                    })
                  }
                />
              ) : activeDay === stop.day ? (
                <ItineraryComposer
                  tourId={tourId}
                  days={days}
                  day={stop.day}
                  editing={null}
                  onCancelEdit={onCancelEdit}
                  onCreated={onCreated}
                />
              ) : (
                <button
                  type="button"
                  disabled={!canCreate}
                  aria-pressed={activeDay === stop.day}
                  onClick={() => onRequestDay(stop.day)}
                  className={cn(
                    "group flex min-h-20 w-full items-center justify-between gap-3 rounded-xl border border-dashed px-4 py-3 text-left text-sm transition-colors disabled:cursor-default",
                    activeDay === stop.day
                      ? "border-primary bg-primary/5 text-foreground ring-2 ring-primary/20"
                      : "border-muted-foreground/40 text-muted-foreground enabled:hover:border-primary enabled:hover:bg-primary/5 enabled:hover:text-foreground",
                  )}
                >
                  <span>
                    {activeDay === stop.day
                      ? "Cargando este día en la bitácora…"
                      : "Este día todavía no tiene relato."}
                  </span>
                  {canCreate && activeDay !== stop.day ? (
                    <span className="inline-flex shrink-0 items-center gap-1 text-xs font-medium text-primary">
                      <PlusIcon className="size-3.5" />
                      Cargar este día
                    </span>
                  ) : null}
                </button>
              )}
            </li>
          );
        })}
      </ol>

      <ManageDayPhotosDialog
        tourId={tourId}
        itinerary={managingPhotos?.itinerary ?? null}
        allImages={allImages}
        itineraries={itineraries}
        initialPreviewImage={managingPhotos?.initialImage ?? null}
        open={managingPhotos !== null}
        onOpenChange={(open) => {
          if (!open) setManagingPhotos(null);
        }}
        canUpdate={canUpdate}
      />
    </section>
  );
}

function LoadedStop({
  tourId,
  itinerary,
  isOverflow,
  isEditing,
  canUpdate,
  canDelete,
  dayImages,
  onEdit,
  onDelete,
  onManagePhotos,
}: {
  tourId: string;
  itinerary: ItineraryResponse;
  isOverflow: boolean;
  isEditing: boolean;
  canUpdate: boolean;
  canDelete: boolean;
  dayImages: TourImageResponse[];
  onEdit: () => void;
  onDelete: () => void;
  onManagePhotos: (initialImage?: TourImageResponse) => void;
}) {
  const { assignItinerary } = useAssignTourImageItinerary(tourId);
  const title = itineraryDisplayTitle(itinerary);
  const description = itinerary.description?.trim();
  const day = itineraryDayNumber(itinerary);

  return (
    <article
      className={cn(
        "group relative min-w-0 rounded-xl border border-brand-border bg-card px-3 py-3 shadow-xs transition-colors sm:px-4",
        isOverflow && "border-dashed opacity-75",
        isEditing && "border-primary ring-2 ring-primary/20",
      )}
    >
      <div className="flex items-start justify-between gap-2 sm:gap-3">
        <div className="min-w-0 flex-1">
          <h4
            className={cn(
              "font-heading text-lg font-semibold leading-snug",
              title ? null : "text-muted-foreground italic",
            )}
          >
            {title ?? "Sin título"}
          </h4>
          {description ? (
            <RichTextRenderer value={description} />
          ) : (
            <p className="mt-1 text-xs text-muted-foreground/70 italic">
              Sin relato todavía.
            </p>
          )}

          {/* Fotos asignadas a este día para el brochure */}
          <div className="mt-3 border-t border-brand-border/60 pt-2.5">
            {dayImages.length > 0 ? (
              <div className="space-y-1.5">
                <div className="flex items-center justify-between">
                  <span className="flex items-center gap-1 text-[11px] font-medium text-muted-foreground">
                    <ImageIcon className="size-3 text-primary" />
                    Fotos para brochure ({dayImages.length})
                  </span>
                  {canUpdate ? (
                    <Button
                      type="button"
                      variant="ghost"
                      size="xs"
                      className="h-6 px-1.5 text-[11px] text-primary hover:text-primary"
                      onClick={() => onManagePhotos()}
                    >
                      <PlusIcon className="mr-1 size-3" />
                      Gestionar fotos
                    </Button>
                  ) : null}
                </div>

                <div className="flex flex-wrap gap-2 pt-0.5">
                  {dayImages.map((img) => (
                    <div
                      key={img.id}
                      className="group/photo relative size-14 cursor-pointer overflow-hidden rounded-t-xl rounded-b-md border border-brand-border bg-muted shadow-2xs transition-all hover:border-primary hover:scale-105 sm:size-16"
                      onClick={() => onManagePhotos(img)}
                      title="Ver foto en grande y gestionar"
                    >
                      <img
                        src={img.url}
                        alt={img.altText ?? ""}
                        className="size-full object-cover transition-transform group-hover/photo:scale-110"
                      />
                      {canUpdate ? (
                        <button
                          type="button"
                          className="absolute top-0.5 right-0.5 flex size-4.5 items-center justify-center rounded-full bg-black/80 text-white opacity-0 transition-opacity hover:bg-destructive group-hover/photo:opacity-100"
                          title="Quitar foto de este día"
                          onClick={(e) => {
                            e.stopPropagation();
                            const currentIds = getImageItineraryIds(img);
                            const nextIds = currentIds.filter(
                              (id) => id !== itinerary.id,
                            );
                            assignItinerary(img.id, nextIds);
                          }}
                        >
                          <XIcon className="size-2.5" />
                        </button>
                      ) : null}
                    </div>
                  ))}
                </div>
              </div>
            ) : canUpdate ? (
              <Button
                type="button"
                variant="ghost"
                size="xs"
                className="-ml-1 h-6 text-[11px] text-muted-foreground hover:text-foreground"
                onClick={() => onManagePhotos()}
              >
                <ImageIcon className="mr-1.5 size-3 text-muted-foreground" />
                Asignar fotos para el brochure PDF
              </Button>
            ) : null}
          </div>

          {isOverflow ? (
            <p className="mt-2 text-xs text-destructive">
              Este día supera la duración actual del tour.
            </p>
          ) : null}
        </div>
        <div className="flex shrink-0 items-center gap-0.5 opacity-60 transition-opacity group-hover:opacity-100 focus-within:opacity-100">
          {canUpdate ? (
            <Button
              type="button"
              variant="ghost"
              size="icon-sm"
              aria-label={`Editar el día ${day}`}
              aria-pressed={isEditing}
              onClick={onEdit}
            >
              <PencilIcon />
            </Button>
          ) : null}
          {canDelete ? (
            <Button
              type="button"
              variant="ghost"
              size="icon-sm"
              aria-label={`Eliminar el día ${day}`}
              onClick={onDelete}
            >
              <Trash2Icon />
            </Button>
          ) : null}
        </div>
      </div>
    </article>
  );
}
