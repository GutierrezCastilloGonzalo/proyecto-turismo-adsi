"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import {
  CheckCircle2Icon,
  CheckIcon,
  Loader2Icon,
  NotebookPenIcon,
  PencilLineIcon,
  PlusIcon,
  XIcon,
} from "lucide-react";
import { useEffect, useId, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";

import { EntityI18nProvider } from "@/components/entity-i18n/entity-i18n-context";
import { EntityTranslationsTrigger } from "@/components/entity-i18n/entity-translations-trigger";
import { RichTextEditor } from "@/components/rich-content/rich-text-editor";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import type { FetchErrorResponse } from "@/lib/api";

import { useCreateTourItinerary } from "../../_hooks/use-create-tour-itinerary";
import { useUpdateTourItinerary } from "../../_hooks/use-update-tour-itinerary";
import {
  type ItineraryFormValues,
  itinerarySchema,
  TEXT_MAX_LENGTH,
  toCreateItineraryBody,
  toUpdateItineraryBody,
} from "../../_schemas/itinerary-schema";
import {
  type ItineraryResponse,
  itineraryDayNumber,
} from "../../_types/itinerary";

type Props = {
  tourId: string;
  days: number;
  /** Día a cargar (lo decide la pestaña: hueco elegido o el primero libre); null = completo. */
  day: number | null;
  /** Día que se está editando (lápiz en la línea de tiempo); null = alta. */
  editing: ItineraryResponse | null;
  onCancelEdit: () => void;
  onCreated: () => void;
};

function valuesOf(itinerary: ItineraryResponse): ItineraryFormValues {
  return {
    dayNumber: itineraryDayNumber(itinerary),
    title: itinerary.title ?? "",
    description: itinerary.description ?? "",
  };
}

/**
 * Bitácora al costado de la línea de tiempo: crea o edita un día sin salir de la
 * pestaña. Al editar, el mismo panel muestra el botón de traducciones — la ficha
 * aparte que había antes no aportaba nada más que eso.
 */
export function ItineraryComposer({
  tourId,
  days,
  day,
  editing,
  onCancelEdit,
  onCreated,
}: Props) {
  const titleId = useId();
  const descriptionId = useId();
  const create = useCreateTourItinerary(tourId, { redirect: false });
  const update = useUpdateTourItinerary(tourId, { redirect: false });
  const isPending = create.isPending || update.isPending;

  const isEditing = editing !== null;
  const isComplete = day === null && !isEditing;

  const form = useForm<ItineraryFormValues>({
    resolver: zodResolver(itinerarySchema),
    defaultValues: { dayNumber: day ?? 1, title: "", description: "" },
  });
  const { setFocus, reset } = form;

  // Entrar/salir de edición recarga el formulario con ese día (o lo vacía).
  useEffect(() => {
    if (editing) {
      reset(valuesOf(editing));
      setFocus("title");
      return;
    }
    reset({ dayNumber: day ?? 1, title: "", description: "" });
    // Sólo al cambiar de modo: el día del alta se sincroniza en el effect de abajo sin
    // borrar lo que el usuario ya escribió.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [editing, reset, setFocus]);

  // Al elegir otro hueco, el foco va al título para escribir directo.
  useEffect(() => {
    if (editing || day === null) return;
    setFocus("title");
  }, [day, editing, setFocus]);

  // El día nunca lo tipea el usuario: es el del hueco (alta) o el del día abierto (edición).
  const currentDay = editing ? itineraryDayNumber(editing) : (day ?? 1);

  const title = form.watch("title");
  const description = form.watch("description");
  const sourceValues = useMemo(
    () => ({ title, description }),
    [title, description],
  );

  function handleMutationError(error: unknown) {
    const err = error as FetchErrorResponse;
    if (err?.status !== 409) return;
    form.setError("dayNumber", {
      type: "server",
      message: err.message || "Ya existe un día con ese número en este tour",
    });
  }

  const submit = form.handleSubmit((raw) => {
    const values = { ...raw, dayNumber: currentDay };
    if (editing) {
      update.updateItinerary(
        {
          params: { path: { tourId, itineraryId: editing.id } },
          body: toUpdateItineraryBody(values),
        },
        { onError: handleMutationError, onSuccess: onCancelEdit },
      );
      return;
    }
    create.createItinerary(
      {
        params: { path: { tourId } },
        body: toCreateItineraryBody(values),
      },
      {
        onError: handleMutationError,
        onSuccess: () => {
          reset({ dayNumber: currentDay, title: "", description: "" });
          onCreated();
        },
      },
    );
  });

  return (
    <EntityI18nProvider
      entityType="Itinerary"
      entityId={editing?.id ?? null}
      sourceValues={sourceValues}
    >
      <aside className="min-w-0 rounded-2xl border border-brand-border bg-card p-4 sm:p-5">
        <span className="flex items-center gap-1.5 text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
          {isEditing ? (
            <PencilLineIcon className="size-3.5 shrink-0" />
          ) : (
            <NotebookPenIcon className="size-3.5 shrink-0" />
          )}
          Bitácora de viaje
        </span>
        <h3 className="mt-1 font-heading text-xl font-semibold leading-tight sm:text-2xl">
          {isEditing
            ? `Editando el día ${String(itineraryDayNumber(editing)).padStart(2, "0")}`
            : "Arma tu itinerario"}
        </h3>
        <p className="mt-1 text-sm text-muted-foreground">
          {isEditing
            ? "Los cambios se ven en la línea de tiempo al guardar."
            : "Elige un hueco en la línea de tiempo o completa el siguiente."}
        </p>

        {isComplete ? (
          <div className="mt-5 flex items-start gap-2 rounded-lg border border-dashed border-primary/40 bg-primary/5 px-3 py-3 text-sm">
            <CheckCircle2Icon className="mt-0.5 size-4 shrink-0 text-primary" />
            <span>
              Los {days} días del tour ya están cargados. Para retocar uno, usa
              el lápiz en la línea de tiempo.
            </span>
          </div>
        ) : (
          <form className="mt-5 space-y-4" noValidate onSubmit={submit}>
            {/* El día no se pregunta: lo fija el hueco elegido en la línea de tiempo (o el
                primer hueco libre). Lo único que puede fallar es un 409 si alguien lo cargó
                en paralelo, y eso se muestra abajo. */}
            <div className="flex items-center gap-3">
              <span className="flex size-12 shrink-0 flex-col items-center justify-center rounded-lg bg-primary text-primary-foreground">
                <span className="text-[9px] leading-none font-medium tracking-wide uppercase">
                  Día
                </span>
                <span className="font-heading text-xl leading-none font-semibold tabular-nums">
                  {String(currentDay).padStart(2, "0")}
                </span>
              </span>
              <Controller
                name="title"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid} className="flex-1">
                    <FieldLabel htmlFor={titleId}>Título</FieldLabel>
                    <Input
                      {...field}
                      id={titleId}
                      placeholder="Ej. Llegada y paseo"
                      aria-invalid={fieldState.invalid}
                      disabled={isPending}
                      autoComplete="off"
                      maxLength={TEXT_MAX_LENGTH}
                    />
                  </Field>
                )}
              />
            </div>
            {form.formState.errors.title ? (
              <FieldError errors={[form.formState.errors.title]} />
            ) : null}
            {form.formState.errors.dayNumber ? (
              <FieldError errors={[form.formState.errors.dayNumber]} />
            ) : null}

            <Controller
              name="description"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={descriptionId}>Relato</FieldLabel>
                  <div id={descriptionId} aria-invalid={fieldState.invalid}>
                    <RichTextEditor
                      value={field.value ?? ""}
                      onChange={field.onChange}
                      disabled={isPending}
                      maxVisibleCharacters={TEXT_MAX_LENGTH}
                    />
                  </div>
                  <FieldDescription>
                    {isEditing
                      ? "Vacío borra el relato existente."
                      : "Opcional."}
                  </FieldDescription>
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />

            {isEditing ? (
              <div className="space-y-2">
                <div className="flex flex-col gap-2 sm:flex-row">
                  <Button
                    type="submit"
                    className="w-full sm:flex-1"
                    disabled={isPending || !form.formState.isDirty}
                  >
                    {isPending ? (
                      <Loader2Icon className="size-4 animate-spin" />
                    ) : (
                      <CheckIcon className="size-4" />
                    )}
                    Guardar cambios
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    disabled={isPending}
                    onClick={onCancelEdit}
                  >
                    <XIcon className="size-4" />
                    Cancelar
                  </Button>
                </div>
                {/* Sólo al editar: la traducción necesita el id del día. */}
                <EntityTranslationsTrigger className="w-full" />
              </div>
            ) : (
              <Button type="submit" className="w-full" disabled={isPending}>
                {isPending ? (
                  <Loader2Icon className="size-4 animate-spin" />
                ) : (
                  <PlusIcon className="size-4" />
                )}
                Agregar día
              </Button>
            )}
          </form>
        )}
      </aside>
    </EntityI18nProvider>
  );
}
