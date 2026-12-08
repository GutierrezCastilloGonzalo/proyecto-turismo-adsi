"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useId } from "react";
import { Controller, useForm } from "react-hook-form";
import { z } from "zod";

import { RichTextEditor } from "@/components/rich-content/rich-text-editor";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import {
  RICH_TEXT_MAX_STORED_LENGTH,
  TEXT_MAX_LENGTH,
} from "../../../tours/_schemas/itinerary-schema";

const schema = z.object({
  title: z
    .string()
    .trim()
    .min(1, "El título es obligatorio")
    .max(
      TEXT_MAX_LENGTH,
      `El título no puede superar ${TEXT_MAX_LENGTH} caracteres`,
    ),
  description: z
    .string()
    .trim()
    .max(RICH_TEXT_MAX_STORED_LENGTH, "El relato es demasiado largo")
    .optional(),
});

export type DayFormValues = z.infer<typeof schema>;

type Props = {
  /** Título de la bitácora: "Editando el día 03" / "Nuevo día". */
  heading: string;
  dayNumber: number | null;
  defaultValues?: DayFormValues;
  isPending: boolean;
  submitLabel: string;
  onSubmit: (values: DayFormValues) => Promise<void>;
  onCancel: () => void;
};

/**
 * La bitácora del día del paquete: misma placa y editor que la del tour, sin
 * i18n (el itinerario del paquete vive en una sola lengua, la de la cotización).
 */
export function BookingItineraryDayEditor({
  heading,
  dayNumber,
  defaultValues,
  isPending,
  submitLabel,
  onSubmit,
  onCancel,
}: Props) {
  const titleId = useId();
  const form = useForm<DayFormValues>({
    resolver: zodResolver(schema),
    defaultValues: defaultValues ?? { title: "", description: "" },
  });

  return (
    <form
      onSubmit={form.handleSubmit(onSubmit)}
      className="min-w-0 rounded-xl border border-primary bg-card px-4 py-4 shadow-xs ring-2 ring-primary/20"
    >
      <p className="text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
        Bitácora del paquete
      </p>
      <h4 className="font-heading text-xl font-semibold">{heading}</h4>

      <div className="mt-4 grid gap-4">
        <div className="flex items-end gap-3">
          {dayNumber !== null ? (
            <div className="shrink-0 rounded-lg border border-brand-border bg-background px-3 py-1.5 text-center">
              <span className="block text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
                Día
              </span>
              <span className="block font-heading text-2xl leading-none font-semibold tabular-nums">
                {String(dayNumber).padStart(2, "0")}
              </span>
            </div>
          ) : null}
          <Controller
            name="title"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field
                data-invalid={fieldState.invalid}
                className="min-w-0 flex-1"
              >
                <FieldLabel htmlFor={titleId}>Título</FieldLabel>
                <Input
                  {...field}
                  id={titleId}
                  placeholder="Cusco – Valle Sagrado"
                  disabled={isPending}
                  aria-invalid={fieldState.invalid}
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />
        </div>

        <Controller
          name="description"
          control={form.control}
          render={({ field, fieldState }) => (
            <Field data-invalid={fieldState.invalid}>
              <FieldLabel>Relato</FieldLabel>
              <RichTextEditor
                value={field.value ?? ""}
                onChange={field.onChange}
                disabled={isPending}
              />
              {fieldState.invalid ? (
                <FieldError errors={[fieldState.error]} />
              ) : null}
            </Field>
          )}
        />
      </div>

      <div className="mt-4 flex justify-end gap-2">
        <Button
          type="button"
          variant="ghost"
          onClick={onCancel}
          disabled={isPending}
        >
          Cancelar
        </Button>
        <Button type="submit" disabled={isPending}>
          {isPending ? <Loader2Icon className="size-4 animate-spin" /> : null}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
