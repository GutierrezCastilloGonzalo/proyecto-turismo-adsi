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

import { useCreateRecommendation } from "../_hooks/use-create-recommendation";
import { useUpdateRecommendation } from "../_hooks/use-update-recommendation";
import {
  NAME_MAX_LENGTH,
  type RecommendationFormValues,
  recommendationSchema,
  toCreateRecommendationBody,
  toUpdateRecommendationBody,
} from "../_schemas/recommendation-schema";
import type { RecommendationResponse } from "../_types/recommendation";

type RecommendationFormProps =
  | { mode: "create"; recommendation?: undefined }
  | { mode: "edit" | "view"; recommendation: RecommendationResponse };

export function RecommendationForm({
  mode,
  recommendation,
}: RecommendationFormProps) {
  const nameId = useId();
  const { createRecommendation, isPending: isCreating } =
    useCreateRecommendation();
  const { updateRecommendation, isPending: isUpdating } =
    useUpdateRecommendation();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<RecommendationFormValues>({
    resolver: zodResolver(recommendationSchema),
    defaultValues:
      mode !== "create" && recommendation
        ? { name: recommendation.name ?? "" }
        : { name: "" },
  });

  const name = form.watch("name");
  const sourceValues = useMemo(() => ({ name }), [name]);

  return (
    <EntityI18nProvider
      entityType="Recommendation"
      entityId={recommendation?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createRecommendation({
              body: toCreateRecommendationBody(values),
            });
            return;
          }
          if (mode === "view") return;
          updateRecommendation(
            {
              params: { path: { recommendationId: recommendation.id } },
              body: toUpdateRecommendationBody(values),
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
                      placeholder="Ej. Llevar bloqueador solar"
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
            listHref="/recommendations"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty}
            submitLabel={
              mode === "create" ? "Crear recomendación" : "Guardar cambios"
            }
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
