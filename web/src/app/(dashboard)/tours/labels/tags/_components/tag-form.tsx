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

import { useCreateTag } from "../_hooks/use-create-tag";
import { useUpdateTag } from "../_hooks/use-update-tag";
import {
  NAME_MAX_LENGTH,
  type TagFormValues,
  tagSchema,
  toCreateTagBody,
  toUpdateTagBody,
} from "../_schemas/tag-schema";
import type { TagResponse } from "../_types/tag";

type TagFormProps =
  | { mode: "create"; tag?: undefined }
  | { mode: "edit" | "view"; tag: TagResponse };

export function TagForm({ mode, tag }: TagFormProps) {
  const nameId = useId();
  const { createTag, isPending: isCreating } = useCreateTag();
  const { updateTag, isPending: isUpdating } = useUpdateTag();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<TagFormValues>({
    resolver: zodResolver(tagSchema),
    defaultValues:
      mode !== "create" && tag ? { name: tag.name ?? "" } : { name: "" },
  });

  const name = form.watch("name");
  const sourceValues = useMemo(() => ({ name }), [name]);

  return (
    <EntityI18nProvider
      entityType="Tag"
      entityId={tag?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createTag({
              body: toCreateTagBody(values),
            });
            return;
          }
          if (mode === "view") return;
          updateTag(
            {
              params: { path: { tagId: tag.id } },
              body: toUpdateTagBody(values),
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
                      placeholder="Ej. Apto niños"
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
            listHref="/tours/labels/tags"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty}
            submitLabel={
              mode === "create" ? "Crear palabra clave" : "Guardar cambios"
            }
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
