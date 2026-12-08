"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useId, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";

import { EntityI18nProvider } from "@/components/entity-i18n/entity-i18n-context";
import { EntityTranslationsTrigger } from "@/components/entity-i18n/entity-translations-trigger";
import { TranslatableFieldLabel } from "@/components/entity-i18n/translatable-field-label";
import { FormLayout, FormSection } from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { Field, FieldError, FieldGroup } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useCreateDestination } from "../_hooks/use-create-destination";
import { useUpdateDestination } from "../_hooks/use-update-destination";
import {
  type DestinationFormValues,
  destinationSchema,
  NAME_MAX_LENGTH,
  toCreateDestinationBody,
  toUpdateDestinationBody,
} from "../_schemas/destination-schema";
import type { DestinationResponse } from "../_types/destination";

type DestinationFormProps =
  | { mode: "create"; destination?: undefined }
  | { mode: "edit" | "view"; destination: DestinationResponse };

export function DestinationForm({ mode, destination }: DestinationFormProps) {
  const nameId = useId();
  const { createDestination, isPending: isCreating } = useCreateDestination();
  const { updateDestination, isPending: isUpdating } = useUpdateDestination();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<DestinationFormValues>({
    resolver: zodResolver(destinationSchema),
    defaultValues:
      mode !== "create" && destination
        ? { name: destination.name ?? "" }
        : { name: "" },
  });

  const name = form.watch("name");
  const sourceValues = useMemo(() => ({ name }), [name]);

  return (
    <EntityI18nProvider
      entityType="Destination"
      entityId={destination?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createDestination({
              body: toCreateDestinationBody(values),
            });
            return;
          }
          if (mode === "view") return;
          updateDestination(
            {
              params: { path: { destinationId: destination.id } },
              body: toUpdateDestinationBody(values),
            },
            { onSuccess: () => form.reset(values) },
          );
        })}
        noValidate
      >
        <FormLayout>
          <FormSection description="El nombre se carga acá en español. Las traducciones a otros idiomas se cargan con el botón «Traducir para la web».">
            <FieldGroup>
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <TranslatableFieldLabel htmlFor={nameId}>
                      Nombre
                    </TranslatableFieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder="Ej. Cusco"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="off"
                      maxLength={NAME_MAX_LENGTH}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>

            <EntityTranslationsTrigger />
          </FormSection>

          <FormPageActions
            listHref="/tours/labels/destinations"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty}
            submitLabel={
              mode === "create" ? "Crear destino" : "Guardar cambios"
            }
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
