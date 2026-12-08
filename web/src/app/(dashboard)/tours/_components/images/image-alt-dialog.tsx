"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { CheckIcon, ImageOffIcon, PlusIcon, StarIcon } from "lucide-react";
import { useEffect, useId, useMemo, useState } from "react";
import { Controller, useForm } from "react-hook-form";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";

import { useAssignTourImageItinerary } from "../../_hooks/use-assign-tour-image-itinerary";
import { useSetTourImageCover } from "../../_hooks/use-set-tour-image-cover";
import { useTourItineraries } from "../../_hooks/use-tour-itineraries";
import { useUpdateTourImageAlt } from "../../_hooks/use-update-tour-image-alt";
import {
  ALT_TEXT_MAX_LENGTH,
  type TourImageAltFormValues,
  toAltTextBody,
  tourImageAltSchema,
} from "../../_schemas/tour-image-schema";
import {
  getImageItineraryIds,
  type TourImageResponse,
} from "../../_types/tour-image";

type ImageAltDialogProps = {
  tourId: string;
  image: TourImageResponse | null;
  allImages?: TourImageResponse[];
  open: boolean;
  onOpenChange: (open: boolean) => void;
  canUpdate?: boolean;
};

export function ImageAltDialog({
  tourId,
  image,
  allImages,
  open,
  onOpenChange,
  canUpdate = true,
}: ImageAltDialogProps) {
  const altTextId = useId();

  const { updateAltTextAsync, isPending: isUpdatingAlt } =
    useUpdateTourImageAlt(tourId);
  const { assignItineraryAsync, isPending: isAssigningItinerary } =
    useAssignTourImageItinerary(tourId);
  const { setCoverAsync, isPending: isSettingCover } =
    useSetTourImageCover(tourId);
  const { data: itineraries, isLoading: isLoadingItineraries } =
    useTourItineraries(tourId, open);

  const [selectedItineraryIds, setSelectedItineraryIds] = useState<string[]>(
    [],
  );
  const [failedUrl, setFailedUrl] = useState<string | null>(null);

  const form = useForm<TourImageAltFormValues>({
    resolver: zodResolver(tourImageAltSchema),
    defaultValues: { altText: "" },
  });

  // El diálogo se monta una vez y cambia de imagen: sin este reset los campos
  // quedarían con los valores de la imagen anterior.
  useEffect(() => {
    form.reset({ altText: image?.altText ?? "" });
    setSelectedItineraryIds(image ? getImageItineraryIds(image) : []);
    setFailedUrl(null);
  }, [image, form]);

  const sortedItineraries = useMemo(() => {
    if (!itineraries) return [];
    return [...itineraries].sort(
      (a, b) => Number(a.dayNumber) - Number(b.dayNumber),
    );
  }, [itineraries]);

  const photosCountByItinerary = useMemo(() => {
    const map = new Map<string, number>();
    if (!allImages) return map;
    for (const img of allImages) {
      if (image && img.id === image.id) continue;
      for (const itinId of getImageItineraryIds(img)) {
        map.set(itinId, (map.get(itinId) ?? 0) + 1);
      }
    }
    return map;
  }, [allImages, image]);

  if (!image) return null;

  const isPending = isUpdatingAlt || isAssigningItinerary || isSettingCover;

  const handleSetCover = async () => {
    try {
      await setCoverAsync({ params: { path: { tourId, imageId: image.id } } });
    } catch {
      // Los toasts de error se emiten directamente en el hook.
    }
  };

  const onSubmit = form.handleSubmit(async (values) => {
    const currentAlt = image.altText ?? "";
    const nextAlt = values.altText ?? "";
    const isAltChanged = currentAlt !== nextAlt;

    const currentIds = [...getImageItineraryIds(image)].sort();
    const nextIds = [...selectedItineraryIds].sort();
    const isItineraryChanged =
      currentIds.length !== nextIds.length ||
      currentIds.some((id, idx) => id !== nextIds[idx]);

    try {
      const tasks: Promise<unknown>[] = [];
      if (isAltChanged) {
        tasks.push(
          updateAltTextAsync({
            params: { path: { tourId, imageId: image.id } },
            body: toAltTextBody(values),
          }),
        );
      }
      if (isItineraryChanged) {
        tasks.push(assignItineraryAsync(image.id, selectedItineraryIds));
      }

      if (tasks.length > 0) {
        await Promise.all(tasks);
      }
      onOpenChange(false);
    } catch {
      // Los toasts de error se emiten directamente en los hooks.
    }
  });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[92vh] w-[95vw] sm:max-w-3xl overflow-y-auto p-6 sm:p-7">
        <DialogHeader className="border-b border-brand-border/60 pb-4">
          <div className="flex flex-wrap items-center gap-2">
            <DialogTitle className="text-lg font-semibold">
              Editar imagen
            </DialogTitle>
            {image.isCover ? (
              <Badge
                className="gap-1 bg-amber-500 text-white font-medium shadow-xs border-none"
                variant="default"
              >
                <StarIcon className="size-3 fill-white" />
                Portada oficial
              </Badge>
            ) : null}
          </div>
          <DialogDescription>
            Configura el texto descriptivo, asóciala a uno o varios días del
            itinerario, o establécela como portada oficial del tour y sus
            cotizaciones.
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={onSubmit} className="space-y-6 pt-3" noValidate>
          <div className="grid grid-cols-1 items-start gap-6 md:grid-cols-12">
            {/* Columna Izquierda: Vista previa de la fotografía y estado de portada */}
            <div className="flex flex-col gap-3 md:col-span-5">
              <div className="relative flex aspect-4/3 w-full items-center justify-center overflow-hidden rounded-xl border border-brand-border bg-muted/40 shadow-xs">
                {failedUrl === image.url ? (
                  <div className="flex flex-col items-center justify-center gap-1.5 p-4 text-center">
                    <ImageOffIcon className="size-6 text-muted-foreground" />
                    <p className="text-xs text-muted-foreground">
                      No se pudo cargar la vista previa.
                    </p>
                  </div>
                ) : (
                  <img
                    src={image.url}
                    alt={image.altText ?? "Vista previa de la imagen"}
                    className="size-full object-cover"
                    onError={() => setFailedUrl(image.url)}
                  />
                )}
                {image.isCover ? (
                  <div className="absolute top-2 left-2 z-10">
                    <Badge className="gap-1 border-none bg-amber-500 font-medium text-white shadow-sm">
                      <StarIcon className="size-3 fill-white" />
                      Portada
                    </Badge>
                  </div>
                ) : null}
              </div>

              {/* Botón para marcar como portada o mensaje si ya lo es */}
              {canUpdate ? (
                image.isCover ? (
                  <div className="flex items-center gap-2.5 rounded-lg border border-amber-200/80 bg-amber-50/70 p-3 text-xs text-amber-900 dark:border-amber-900/50 dark:bg-amber-950/30 dark:text-amber-200">
                    <StarIcon className="size-4 shrink-0 fill-amber-500 text-amber-600" />
                    <span>
                      Esta fotografía se muestra en la carátula principal del
                      tour y en los presupuestos de reserva.
                    </span>
                  </div>
                ) : (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    className="w-full gap-2 border-amber-300/80 bg-amber-50/50 font-medium text-amber-900 hover:bg-amber-100 hover:text-amber-950 dark:border-amber-700/60 dark:bg-amber-950/30 dark:text-amber-200"
                    onClick={handleSetCover}
                    disabled={isPending}
                  >
                    <StarIcon className="size-4 fill-amber-400 text-amber-600" />
                    Establecer como foto de portada
                  </Button>
                )
              ) : null}
            </div>

            {/* Columna Derecha: Campos de edición */}
            <div className="space-y-4 md:col-span-7">
              <Controller
                name="altText"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={altTextId}>
                      Texto alternativo (Alt text)
                    </FieldLabel>
                    <Input
                      {...field}
                      id={altTextId}
                      value={field.value ?? ""}
                      placeholder="Ej. Vista panorámica al amanecer"
                      aria-invalid={fieldState.invalid}
                      disabled={isPending}
                      maxLength={ALT_TEXT_MAX_LENGTH}
                    />
                    <FieldDescription>
                      Describe la imagen para accesibilidad y motores de
                      búsqueda.
                    </FieldDescription>
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />

              <div className="space-y-2">
                <div className="flex items-center justify-between">
                  <FieldLabel>Días de itinerario (Documentos PDF)</FieldLabel>
                  {selectedItineraryIds.length > 0 ? (
                    <button
                      type="button"
                      onClick={() => setSelectedItineraryIds([])}
                      disabled={isPending}
                      className="text-[11px] font-medium text-muted-foreground hover:text-destructive transition-colors cursor-pointer"
                    >
                      Desmarcar todos (Galería general)
                    </button>
                  ) : null}
                </div>

                {isLoadingItineraries ? (
                  <div className="rounded-lg border border-brand-border/60 bg-muted/20 p-4 text-xs text-muted-foreground">
                    Cargando días del tour...
                  </div>
                ) : sortedItineraries.length === 0 ? (
                  <div className="rounded-lg border border-dashed border-brand-border/60 bg-muted/20 p-4 text-xs text-muted-foreground text-center">
                    El tour aún no tiene días de itinerario cargados.
                  </div>
                ) : (
                  <div className="flex flex-wrap gap-2 max-h-48 overflow-y-auto p-2 rounded-lg border border-brand-border/60 bg-muted/20">
                    {sortedItineraries.map((itin) => {
                      const isSelected = selectedItineraryIds.includes(itin.id);
                      const otherPhotosCount =
                        photosCountByItinerary.get(itin.id) ?? 0;
                      const isDayFull = otherPhotosCount >= 3;

                      return (
                        <button
                          key={itin.id}
                          type="button"
                          disabled={isPending || (!isSelected && isDayFull)}
                          title={
                            !isSelected && isDayFull
                              ? `El Día ${itin.dayNumber} ya tiene el máximo permitido de 3 fotografías.`
                              : undefined
                          }
                          onClick={() => {
                            if (!isSelected && isDayFull) {
                              toast.error(
                                `El Día ${itin.dayNumber} ya tiene el máximo permitido de 3 fotografías.`,
                              );
                              return;
                            }
                            setSelectedItineraryIds((prev) =>
                              prev.includes(itin.id)
                                ? prev.filter((id) => id !== itin.id)
                                : [...prev, itin.id],
                            );
                          }}
                          className={cn(
                            "flex items-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs font-medium transition-all cursor-pointer",
                            isSelected
                              ? "border-primary bg-primary text-primary-foreground shadow-2xs"
                              : isDayFull
                                ? "border-brand-border/40 bg-muted/40 text-muted-foreground/50 opacity-60 cursor-not-allowed"
                                : "border-brand-border bg-card text-muted-foreground hover:border-primary/50 hover:text-foreground hover:bg-muted/40",
                          )}
                        >
                          {isSelected ? (
                            <CheckIcon className="size-3.5 stroke-[2.5]" />
                          ) : (
                            <PlusIcon className="size-3.5 opacity-60" />
                          )}
                          <span>
                            Día {itin.dayNumber}
                            {itin.title ? `: ${itin.title}` : ""}
                            {!isSelected && isDayFull ? " (Lleno 3/3)" : ""}
                          </span>
                        </button>
                      );
                    })}
                  </div>
                )}

                <FieldDescription>
                  {selectedItineraryIds.length === 0
                    ? "Sin día asignado (aparece en la galería general). Puedes seleccionar uno o varios días para ilustrarlos en el PDF del tour y del voucher de reserva."
                    : `Esta fotografía ilustrará la cabecera arqueada de ${
                        selectedItineraryIds.length === 1
                          ? "este día"
                          : `estos ${selectedItineraryIds.length} días`
                      } en el PDF del tour y del voucher de reserva.`}
                </FieldDescription>
              </div>
            </div>
          </div>

          <DialogFooter className="border-t border-brand-border/60 pt-4">
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={() => onOpenChange(false)}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={isPending}>
              Guardar cambios
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
