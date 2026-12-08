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

import { useCreateTourCategory } from "../_hooks/use-create-tour-category";
import { useUpdateTourCategory } from "../_hooks/use-update-tour-category";
import {
  NAME_MAX_LENGTH,
  type TourCategoryFormValues,
  toCreateTourCategoryBody,
  toUpdateTourCategoryBody,
  tourCategorySchema,
} from "../_schemas/tour-category-schema";
import type { TourCategoryResponse } from "../_types/tour-category";

type TourCategoryFormProps =
  | { mode: "create"; tourCategory?: undefined }
  | { mode: "edit" | "view"; tourCategory: TourCategoryResponse };

export function TourCategoryForm({
  mode,
  tourCategory,
}: TourCategoryFormProps) {
  const nameId = useId();
  const { createTourCategory, isPending: isCreating } = useCreateTourCategory();
  const { updateTourCategory, isPending: isUpdating } = useUpdateTourCategory();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<TourCategoryFormValues>({
    resolver: zodResolver(tourCategorySchema),
    defaultValues:
      mode !== "create" && tourCategory
        ? { name: tourCategory.name ?? "" }
        : { name: "" },
  });

  const name = form.watch("name");
  const sourceValues = useMemo(() => ({ name }), [name]);

  return (
    <EntityI18nProvider
      entityType="TourCategory"
      entityId={tourCategory?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createTourCategory({
              body: toCreateTourCategoryBody(values),
            });
            return;
          }
          if (mode === "view") return;
          updateTourCategory(
            {
              params: { path: { tourCategoryId: tourCategory.id } },
              body: toUpdateTourCategoryBody(values),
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
                      placeholder="Ej. Trekking"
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
            listHref="/tours/labels/categories"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty}
            submitLabel={
              mode === "create" ? "Crear categoría" : "Guardar cambios"
            }
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
