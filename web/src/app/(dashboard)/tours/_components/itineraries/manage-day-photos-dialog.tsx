"use client";

import {
  ArrowLeftIcon,
  CalendarDaysIcon,
  CheckCircle2Icon,
  CheckIcon,
  ChevronLeftIcon,
  ChevronRightIcon,
  ImageIcon,
  Loader2Icon,
  UploadIcon,
  XIcon,
  ZoomInIcon,
} from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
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

import { useAssignTourImageItinerary } from "../../_hooks/use-assign-tour-image-itinerary";
import { useUploadTourImage } from "../../_hooks/use-upload-tour-image";
import {
  ACCEPTED_IMAGE_TYPES_ATTRIBUTE,
  MAX_IMAGES_PER_TOUR,
  validateImageFile,
} from "../../_schemas/tour-image-schema";
import {
  type ItineraryResponse,
  itineraryDayNumber,
  itineraryDisplayTitle,
} from "../../_types/itinerary";
import {
  getImageItineraryIds,
  type TourImageResponse,
} from "../../_types/tour-image";

export const MAX_PHOTOS_PER_DAY = 3;

type ManageDayPhotosDialogProps = {
  tourId: string;
  itinerary: ItineraryResponse | null;
  allImages: TourImageResponse[];
  itineraries: ItineraryResponse[];
  open: boolean;
  onOpenChange: (open: boolean) => void;
  canUpdate: boolean;
  initialPreviewImage?: TourImageResponse | null;
};

export function ManageDayPhotosDialog({
  tourId,
  itinerary,
  allImages,
  itineraries,
  open,
  onOpenChange,
  canUpdate,
  initialPreviewImage = null,
}: ManageDayPhotosDialogProps) {
  const fileInputRef = useRef<HTMLInputElement>(null);
  const { assignItineraryAsync } = useAssignTourImageItinerary(tourId);
  const { uploadImageAsync, isPending: isUploading } =
    useUploadTourImage(tourId);

  const [previewImage, setPreviewImage] = useState<TourImageResponse | null>(
    null,
  );
  const [isProcessing, setIsProcessing] = useState(false);

  // Inicializar o limpiar la imagen en previsualización al abrir/cerrar
  useEffect(() => {
    if (open) {
      setPreviewImage(initialPreviewImage);
    } else {
      setPreviewImage(null);
    }
  }, [open, initialPreviewImage]);

  const dayNumber = itinerary ? itineraryDayNumber(itinerary) : null;
  const dayTitle = itinerary ? itineraryDisplayTitle(itinerary) : null;

  const itineraryDayMap = useMemo(() => {
    const map = new Map<string, number>();
    for (const it of itineraries) {
      map.set(it.id, Number(it.dayNumber));
    }
    return map;
  }, [itineraries]);

  // Fotos ya asociadas a este día
  const assignedToThisDay = useMemo(() => {
    if (!itinerary) return [];
    return allImages.filter((img) =>
      getImageItineraryIds(img).includes(itinerary.id),
    );
  }, [allImages, itinerary]);

  // Otras fotos del tour (no asignadas a este día)
  const otherImages = useMemo(() => {
    if (!itinerary) return [];
    return allImages.filter(
      (img) => !getImageItineraryIds(img).includes(itinerary.id),
    );
  }, [allImages, itinerary]);

  // Navegación en el visor grande entre todas las fotos del tour
  const currentPreviewIndex = previewImage
    ? allImages.findIndex((img) => img.id === previewImage.id)
    : -1;
  const hasPrev = currentPreviewIndex > 0;
  const hasNext =
    currentPreviewIndex >= 0 && currentPreviewIndex < allImages.length - 1;

  function goToPrev() {
    if (hasPrev) {
      setPreviewImage(allImages[currentPreviewIndex - 1]);
    }
  }

  function goToNext() {
    if (hasNext) {
      setPreviewImage(allImages[currentPreviewIndex + 1]);
    }
  }

  useEffect(() => {
    if (!previewImage) return;

    function onKeyDown(e: KeyboardEvent) {
      if (e.key === "ArrowLeft" && hasPrev) {
        goToPrev();
      } else if (e.key === "ArrowRight" && hasNext) {
        goToNext();
      } else if (e.key === "Escape") {
        setPreviewImage(null);
      }
    }

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [previewImage, hasPrev, hasNext, currentPreviewIndex]);

  if (!itinerary) return null;

  async function handleAssignPhoto(targetImage: TourImageResponse) {
    if (!canUpdate || !itinerary) return;
    if (assignedToThisDay.length >= MAX_PHOTOS_PER_DAY) {
      toast.error(
        `Este día ya tiene el máximo permitido de ${MAX_PHOTOS_PER_DAY} fotografías.`,
      );
      return;
    }
    setIsProcessing(true);
    try {
      const currentIds = getImageItineraryIds(targetImage);
      const nextIds = Array.from(new Set([...currentIds, itinerary.id]));
      await assignItineraryAsync(targetImage.id, nextIds);
      toast.success(`Foto asignada al Día ${dayNumber}`);
      setPreviewImage(null);
    } catch {
      // El toast ya lo maneja el hook
    } finally {
      setIsProcessing(false);
    }
  }

  async function handleRemovePhoto(targetImage: TourImageResponse) {
    if (!canUpdate || !itinerary) return;
    setIsProcessing(true);
    try {
      const currentIds = getImageItineraryIds(targetImage);
      const nextIds = currentIds.filter((id) => id !== itinerary.id);
      await assignItineraryAsync(targetImage.id, nextIds);
      toast.success(`Foto desvinculada del Día ${dayNumber}`);
      setPreviewImage(null);
    } catch {
      // El toast ya lo maneja el hook
    } finally {
      setIsProcessing(false);
    }
  }

  async function handleFileUpload(files: FileList | null) {
    if (!files || files.length === 0 || !itinerary) return;

    if (assignedToThisDay.length >= MAX_PHOTOS_PER_DAY) {
      toast.error(
        `Este día ya tiene el máximo permitido de ${MAX_PHOTOS_PER_DAY} fotografías.`,
      );
      return;
    }

    if (allImages.length >= MAX_IMAGES_PER_TOUR) {
      toast.error(
        `El tour ya tiene el máximo de ${MAX_IMAGES_PER_TOUR} fotos.`,
      );
      return;
    }

    const file = files[0];
    const validationError = validateImageFile(file);
    if (validationError) {
      toast.error(`${file.name}: ${validationError}`);
      return;
    }

    try {
      const uploaded = await uploadImageAsync({
        file,
        itineraryId: itinerary.id,
      });
      toast.success(`Foto subida y asignada al Día ${dayNumber}`);
      if (uploaded) {
        setPreviewImage(uploaded);
      }
    } catch (err: unknown) {
      const errMessage = err instanceof Error ? err.message : String(err ?? "");
      if (
        errMessage.includes("SSL") ||
        errMessage.includes("replace-me") ||
        errMessage.includes("handshake")
      ) {
        toast.error(
          "Configuración de almacenamiento pendiente: se requiere configurar Cloudflare R2 en appsettings.json del backend para subir nuevas fotos.",
          { duration: 6000 },
        );
      }
    } finally {
      if (fileInputRef.current) fileInputRef.current.value = "";
    }
  }

  const isPreviewAssignedToThisDay =
    previewImage != null &&
    itinerary != null &&
    getImageItineraryIds(previewImage).includes(itinerary.id);

  const previewOtherAssignedDays =
    previewImage && itinerary
      ? getImageItineraryIds(previewImage)
          .filter((id) => id !== itinerary.id)
          .map((id) => itineraryDayMap.get(id))
          .filter((d): d is number => d != null)
          .sort((a, b) => a - b)
      : [];

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[92vh] w-[96vw] max-w-6xl sm:max-w-4xl md:max-w-5xl lg:max-w-6xl overflow-y-auto p-6 sm:p-8">
        {/* Encabezado del diálogo */}
        <DialogHeader className="border-b border-brand-border/60 pb-5">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="space-y-1">
              <div className="flex items-center gap-2.5">
                <Badge
                  variant="default"
                  className="gap-1.5 px-3 py-1 text-xs font-semibold"
                >
                  <CalendarDaysIcon className="size-3.5" />
                  Día {dayNumber}
                </Badge>
                <DialogTitle className="font-heading text-xl font-bold">
                  {dayTitle ?? "Itinerario de la jornada"}
                </DialogTitle>
              </div>
              <DialogDescription className="text-xs text-muted-foreground">
                Seleccioná qué fotos ilustrarán este día en el brochure PDF con
                el elegante marco arquitectónico arqueado.
              </DialogDescription>
            </div>

            {/* Botón superior de subida directa */}
            {canUpdate && !previewImage ? (
              <div className="shrink-0">
                <input
                  ref={fileInputRef}
                  type="file"
                  accept={ACCEPTED_IMAGE_TYPES_ATTRIBUTE}
                  className="hidden"
                  onChange={(e) => void handleFileUpload(e.target.files)}
                  disabled={
                    isUploading ||
                    allImages.length >= MAX_IMAGES_PER_TOUR ||
                    assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                  }
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  className="gap-2 font-medium shadow-2xs"
                  disabled={
                    isUploading ||
                    allImages.length >= MAX_IMAGES_PER_TOUR ||
                    assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                  }
                  onClick={() => fileInputRef.current?.click()}
                  title={
                    assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                      ? `Límite de ${MAX_PHOTOS_PER_DAY} fotos alcanzado para este día`
                      : undefined
                  }
                >
                  {isUploading ? (
                    <>
                      <Loader2Icon className="size-4 animate-spin" />
                      Subiendo...
                    </>
                  ) : (
                    <>
                      <UploadIcon className="size-4 text-primary" />
                      Subir nueva foto a este día
                    </>
                  )}
                </Button>
              </div>
            ) : null}
          </div>
        </DialogHeader>

        {/* 1. MODO VISTA PREVIA EN GRANDE (LIGHTBOX / PREVIEW INSPECTOR) */}
        {previewImage ? (
          <div className="space-y-5 py-4">
            <div className="flex items-center justify-between">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="gap-1.5 text-xs text-muted-foreground hover:text-foreground"
                onClick={() => setPreviewImage(null)}
              >
                <ArrowLeftIcon className="size-3.5" />
                Volver a la galería de fotos
              </Button>

              <span className="font-mono text-xs text-muted-foreground">
                Foto {currentPreviewIndex + 1} de {allImages.length}
              </span>
            </div>

            {/* Lienzo central de la imagen en grande */}
            <div className="relative flex min-h-[420px] max-h-[60vh] w-full items-center justify-center overflow-hidden rounded-2xl border border-brand-border bg-black/5 p-4 dark:bg-black/35">
              <img
                src={previewImage.url}
                alt={previewImage.altText ?? previewImage.fileName}
                className="max-h-[55vh] max-w-full rounded-xl object-contain shadow-md"
              />

              {/* Botón flecha izquierda */}
              {hasPrev ? (
                <button
                  type="button"
                  className="absolute left-4 top-1/2 flex size-11 -translate-y-1/2 items-center justify-center rounded-full bg-background/90 text-foreground shadow-lg backdrop-blur-xs transition-transform hover:scale-110 hover:bg-background"
                  onClick={goToPrev}
                  aria-label="Foto anterior"
                >
                  <ChevronLeftIcon className="size-6" />
                </button>
              ) : null}

              {/* Botón flecha derecha */}
              {hasNext ? (
                <button
                  type="button"
                  className="absolute right-4 top-1/2 flex size-11 -translate-y-1/2 items-center justify-center rounded-full bg-background/90 text-foreground shadow-lg backdrop-blur-xs transition-transform hover:scale-110 hover:bg-background"
                  onClick={goToNext}
                  aria-label="Siguiente foto"
                >
                  <ChevronRightIcon className="size-6" />
                </button>
              ) : null}
            </div>

            {/* Metadatos y detalles de la imagen */}
            <div className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-brand-border/70 bg-card p-4 shadow-2xs">
              <div className="space-y-1">
                <div className="flex items-center gap-2">
                  <p className="font-mono text-xs font-semibold text-foreground">
                    {previewImage.fileName}
                  </p>
                  {isPreviewAssignedToThisDay ? (
                    <div className="flex flex-wrap items-center gap-1.5">
                      <Badge variant="default" className="gap-1 text-[11px]">
                        <CheckCircle2Icon className="size-3" />
                        Asignada al Día {dayNumber}
                      </Badge>
                      {previewOtherAssignedDays.length > 0 ? (
                        <Badge variant="outline" className="text-[11px]">
                          También en Día
                          {previewOtherAssignedDays.length > 1 ? "s" : ""}{" "}
                          {previewOtherAssignedDays.join(", ")}
                        </Badge>
                      ) : null}
                    </div>
                  ) : previewOtherAssignedDays.length > 0 ? (
                    <Badge variant="secondary" className="text-[11px]">
                      Asignada a Día
                      {previewOtherAssignedDays.length > 1 ? "s" : ""}{" "}
                      {previewOtherAssignedDays.join(", ")}
                    </Badge>
                  ) : (
                    <Badge variant="outline" className="text-[11px]">
                      Galería general (Sin día asignado)
                    </Badge>
                  )}
                </div>

                {previewImage.altText ? (
                  <p className="text-xs text-muted-foreground italic">
                    «{previewImage.altText}»
                  </p>
                ) : (
                  <p className="text-xs text-muted-foreground/60 italic">
                    Sin texto alternativo
                  </p>
                )}
              </div>

              {/* Botones de Aceptar / Asignar / Cancelar */}
              <div className="flex items-center gap-2.5">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={isProcessing}
                  onClick={() => setPreviewImage(null)}
                >
                  Cancelar
                </Button>

                {isPreviewAssignedToThisDay ? (
                  <Button
                    type="button"
                    variant="destructive"
                    size="sm"
                    className="gap-1.5"
                    disabled={isProcessing || !canUpdate}
                    onClick={() => void handleRemovePhoto(previewImage)}
                  >
                    {isProcessing ? (
                      <Loader2Icon className="size-3.5 animate-spin" />
                    ) : (
                      <XIcon className="size-3.5" />
                    )}
                    Quitar de este día
                  </Button>
                ) : (
                  <Button
                    type="button"
                    variant="default"
                    size="sm"
                    className="gap-1.5"
                    disabled={
                      isProcessing ||
                      !canUpdate ||
                      assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                    }
                    onClick={() => void handleAssignPhoto(previewImage)}
                  >
                    {isProcessing ? (
                      <Loader2Icon className="size-3.5 animate-spin" />
                    ) : (
                      <CheckIcon className="size-3.5" />
                    )}
                    {assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                      ? `Límite (${MAX_PHOTOS_PER_DAY} fotos) alcanzado`
                      : previewOtherAssignedDays.length > 0
                        ? `Añadir también a Día ${dayNumber}`
                        : `Asignar a Día ${dayNumber}`}
                  </Button>
                )}
              </div>
            </div>
          </div>
        ) : (
          /* 2. MODO CUADRÍCULA DE FOTOS (GALLERY GRID) */
          <div className="space-y-7 py-3">
            {/* Sección: Fotos asignadas al día */}
            <section className="space-y-3">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2">
                  <h4 className="font-heading text-sm font-semibold text-foreground">
                    Fotos asociadas a este día
                  </h4>
                  <Badge
                    variant={
                      assignedToThisDay.length >= MAX_PHOTOS_PER_DAY
                        ? "default"
                        : "secondary"
                    }
                    className="px-2.5 py-0.5 text-xs font-mono"
                  >
                    {assignedToThisDay.length} / {MAX_PHOTOS_PER_DAY}
                  </Badge>
                </div>
                <span className="text-xs text-muted-foreground">
                  {assignedToThisDay.length === 0
                    ? `Sin fotos asignadas (máx. ${MAX_PHOTOS_PER_DAY})`
                    : assignedToThisDay.length === 1
                      ? "1 cuadro completo en el PDF"
                      : assignedToThisDay.length === 2
                        ? "2 cuadros simétricos en el PDF"
                        : `3 cuadros fotográficos (límite alcanzado)`}
                </span>
              </div>

              {assignedToThisDay.length === 0 ? (
                <div className="flex flex-col items-center justify-center rounded-2xl border border-dashed border-brand-border bg-muted/20 py-8 px-4 text-center">
                  <ImageIcon className="mb-2 size-8 text-muted-foreground/40" />
                  <p className="text-sm font-medium text-foreground">
                    Este día todavía no tiene fotos
                  </p>
                  <p className="max-w-md text-xs text-muted-foreground">
                    Hacé clic en cualquier foto de la galería disponible abajo
                    para previsualizarla en grande y añadirla a este día.
                  </p>
                </div>
              ) : (
                <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4">
                  {assignedToThisDay.map((image) => (
                    <button
                      key={image.id}
                      type="button"
                      onClick={() => setPreviewImage(image)}
                      className="group relative flex flex-col overflow-hidden rounded-xl border-2 border-primary bg-card text-left shadow-xs transition-all hover:scale-[1.02] hover:shadow-md cursor-pointer"
                    >
                      <div className="relative aspect-4/3 w-full overflow-hidden bg-muted">
                        <img
                          src={image.url}
                          alt={image.altText ?? image.fileName}
                          className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                        />
                        <Badge
                          variant="default"
                          className="absolute left-2.5 top-2.5 gap-1 shadow-xs text-[11px]"
                        >
                          <CheckCircle2Icon className="size-3" />
                          Asignada
                        </Badge>
                        <div className="absolute inset-0 flex items-center justify-center bg-black/40 opacity-0 transition-opacity group-hover:opacity-100">
                          <span className="inline-flex items-center gap-1.5 rounded-full bg-background/95 px-3 py-1 text-xs font-medium text-foreground shadow-xs">
                            <ZoomInIcon className="size-3.5 text-primary" />
                            Ver en grande
                          </span>
                        </div>
                      </div>

                      <div className="border-t border-brand-border/40 p-3">
                        <p className="truncate text-xs font-semibold text-foreground">
                          {image.altText ? image.altText : image.fileName}
                        </p>
                        <p className="truncate font-mono text-[10px] text-muted-foreground mt-0.5">
                          {image.fileName}
                        </p>
                      </div>
                    </button>
                  ))}
                </div>
              )}
            </section>

            {/* Sección: Otras fotos de la galería del tour */}
            <section className="space-y-3 pt-2">
              <div className="flex flex-col gap-1 border-t border-brand-border/60 pt-5 sm:flex-row sm:items-center sm:justify-between">
                <div className="flex items-center gap-2">
                  <h4 className="font-heading text-sm font-semibold text-foreground">
                    Fotos disponibles en la galería del tour
                  </h4>
                  <Badge
                    variant="outline"
                    className="px-2.5 py-0.5 text-xs font-mono"
                  >
                    {otherImages.length}
                  </Badge>
                </div>
                <p className="text-xs text-muted-foreground">
                  Hacé clic en cualquier foto para verla en tamaño completo
                  antes de asignar
                </p>
              </div>

              {otherImages.length > 0 ? (
                <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4 pt-1">
                  {otherImages.map((image) => {
                    const assignedDays = getImageItineraryIds(image)
                      .map((id) => itineraryDayMap.get(id))
                      .filter((d): d is number => d != null)
                      .sort((a, b) => a - b);

                    return (
                      <button
                        key={image.id}
                        type="button"
                        onClick={() => setPreviewImage(image)}
                        className="group relative flex flex-col overflow-hidden rounded-xl border border-brand-border bg-card text-left transition-all hover:border-primary hover:scale-[1.02] hover:shadow-md cursor-pointer"
                      >
                        <div className="relative aspect-4/3 w-full overflow-hidden bg-muted">
                          <img
                            src={image.url}
                            alt={image.altText ?? image.fileName}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />

                          <div className="absolute left-2.5 top-2.5 z-10">
                            {assignedDays.length > 0 ? (
                              <Badge
                                variant="secondary"
                                className="shadow-xs text-[11px] font-medium bg-background/90 backdrop-blur-xs"
                              >
                                {assignedDays.length === 1
                                  ? `Día ${assignedDays[0]}`
                                  : `Días ${assignedDays.join(", ")}`}
                              </Badge>
                            ) : (
                              <Badge
                                variant="outline"
                                className="shadow-xs text-[11px] font-medium bg-background/90 backdrop-blur-xs"
                              >
                                General
                              </Badge>
                            )}
                          </div>

                          <div className="absolute inset-0 flex items-center justify-center bg-black/45 opacity-0 transition-opacity group-hover:opacity-100">
                            <span className="inline-flex items-center gap-1.5 rounded-full bg-background/95 px-3 py-1 text-xs font-medium text-foreground shadow-xs">
                              <ZoomInIcon className="size-3.5 text-primary" />
                              Ver y asignar
                            </span>
                          </div>
                        </div>

                        <div className="border-t border-brand-border/40 p-3">
                          <p className="truncate text-xs font-medium text-foreground">
                            {image.altText ? image.altText : image.fileName}
                          </p>
                          <p className="truncate font-mono text-[10px] text-muted-foreground mt-0.5">
                            {image.fileName}
                          </p>
                        </div>
                      </button>
                    );
                  })}
                </div>
              ) : allImages.length === 0 ? (
                <div className="rounded-2xl border border-dashed border-brand-border p-8 text-center">
                  <p className="text-sm text-muted-foreground">
                    El tour no tiene fotos cargadas. Podés usar el botón "Subir
                    nueva foto" arriba para cargar la primera.
                  </p>
                </div>
              ) : (
                <div className="rounded-xl border border-brand-border/60 bg-muted/20 p-4 text-center">
                  <p className="text-xs text-muted-foreground">
                    Todas las fotos de este tour ya están asignadas a este día.
                  </p>
                </div>
              )}
            </section>
          </div>
        )}

        <DialogFooter className="border-t border-brand-border/60 pt-4">
          <Button
            type="button"
            variant="default"
            onClick={() => onOpenChange(false)}
          >
            Listo
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
