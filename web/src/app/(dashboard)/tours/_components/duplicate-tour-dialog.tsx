"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { CopyIcon, Loader2Icon } from "lucide-react";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { Controller, useForm } from "react-hook-form";

import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useDuplicateTour } from "../_hooks/use-duplicate-tour";
import {
  DUPLICATE_TOUR_SECTIONS,
  type DuplicateTourFormValues,
  duplicateTourDefaults,
  duplicateTourSchema,
  toDuplicateTourBody,
} from "../_schemas/duplicate-tour-schema";
import { type TourResponse, tourDisplayName } from "../_types/tour";

type DuplicateTourDialogProps = {
  tour: TourResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function DuplicateTourDialog({
  tour,
  open,
  onOpenChange,
}: DuplicateTourDialogProps) {
  const router = useRouter();
  const { duplicateTourAsync, isPending } = useDuplicateTour();
  const form = useForm<DuplicateTourFormValues>({
    resolver: zodResolver(duplicateTourSchema),
    defaultValues: duplicateTourDefaults(),
  });
  const selectedSections = form.watch("sections");

  useEffect(() => {
    if (!open || !tour) return;
    const baseName = tourDisplayName(tour);
    form.reset({
      name: baseName ? `${baseName} (copia)` : "",
      sections: DUPLICATE_TOUR_SECTIONS.map((section) => section.key),
    });
  }, [form, open, tour]);

  function toggleSection(key: string, checked: boolean) {
    if (key === "details") return;
    const current = new Set(selectedSections);
    if (checked) {
      current.add(key);
    } else {
      current.delete(key);
    }
    form.setValue("sections", Array.from(current), { shouldValidate: true });
  }

  async function handleSubmit(values: DuplicateTourFormValues) {
    if (!tour) return;
    try {
      const created = await duplicateTourAsync({
        params: { path: { tourId: tour.id } },
        body: toDuplicateTourBody(values),
      });
      onOpenChange(false);
      router.push(`/tours/${created.id}`);
    } catch {
      // El hook ya muestra el toast y deja el diálogo abierto para reintentar.
    }
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (isPending) return;
        onOpenChange(next);
      }}
    >
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Duplicar tour</DialogTitle>
          <DialogDescription>
            Crea un tour nuevo a partir de{" "}
            <span className="font-medium text-foreground">
              {tour
                ? (tourDisplayName(tour) ?? "tour sin nombre")
                : "este tour"}
            </span>
            . Elige qué secciones copiar; los datos y traducciones siempre se
            copian.
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={form.handleSubmit(handleSubmit)} className="grid gap-4">
          <Controller
            name="name"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel>Nombre del duplicado</FieldLabel>
                <Input
                  {...field}
                  placeholder="Se sugiere «nombre (copia)»"
                  disabled={isPending}
                  aria-invalid={fieldState.invalid}
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />

          <div className="grid gap-2">
            <p className="text-sm font-medium">Secciones</p>
            {DUPLICATE_TOUR_SECTIONS.map((section) => {
              const checked = selectedSections.includes(section.key);
              return (
                <label
                  key={section.key}
                  className="flex cursor-pointer items-start gap-3 rounded-lg border border-border/70 px-3 py-2"
                >
                  <Checkbox
                    className="mt-0.5"
                    checked={checked}
                    disabled={isPending || section.required}
                    onCheckedChange={(next) =>
                      toggleSection(section.key, next === true)
                    }
                    aria-label={section.label}
                  />
                  <span className="min-w-0">
                    <span className="block text-sm font-medium">
                      {section.label}
                      {section.required ? " (siempre)" : null}
                    </span>
                    <span className="block text-sm text-muted-foreground">
                      {section.description}
                    </span>
                  </span>
                </label>
              );
            })}
            {form.formState.errors.sections ? (
              <p className="text-sm text-destructive">
                {form.formState.errors.sections.message}
              </p>
            ) : null}
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={() => onOpenChange(false)}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={isPending || !tour}>
              {isPending ? (
                <Loader2Icon className="animate-spin" />
              ) : (
                <CopyIcon data-icon="inline-start" />
              )}
              Duplicar
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
