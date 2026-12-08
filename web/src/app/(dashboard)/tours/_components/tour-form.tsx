"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useId, useMemo, useState } from "react";
import { Controller, useForm } from "react-hook-form";

import { EntityI18nProvider } from "@/components/entity-i18n/entity-i18n-context";
import { EntityTranslationsTrigger } from "@/components/entity-i18n/entity-translations-trigger";
import { TranslatableFieldLabel } from "@/components/entity-i18n/translatable-field-label";
import {
  FormBand,
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Textarea } from "@/components/ui/textarea";
import { useAuthorization } from "@/hooks/use-authorization";
import { useCreateTour } from "../_hooks/use-create-tour";
import {
  useSetTourCategories,
  useTourCategories,
} from "../_hooks/use-tour-categories";
import {
  useSetTourDestinations,
  useTourDestinations,
} from "../_hooks/use-tour-destinations";
import { useSetTourTags, useTourTags } from "../_hooks/use-tour-tags";
import { useUpdateTour } from "../_hooks/use-update-tour";
import {
  TEXT_MAX_LENGTH,
  type TourFormValues,
  toCreateTourBody,
  toUpdateTourBody,
  tourSchema,
} from "../_schemas/tour-schema";
import type { TourResponse } from "../_types/tour";
import type {
  PickerItem,
  TourCategoryLinkResponse,
  TourDestinationResponse,
  TourTagResponse,
} from "../_types/tour-link";
import { tourCategoryPermissions } from "../labels/categories/_constants/tour-category-permissions";
import { destinationPermissions } from "../labels/destinations/_constants/destination-permissions";
import { tagPermissions } from "../labels/tags/_constants/tag-permissions";
import { CatalogTagsField } from "./links/catalog-tags-field";
import { useRegisterUnsavedChanges } from "./unsaved-changes-guard";

function categoriesKey(items: TourCategoryLinkResponse[]): string {
  return items
    .map((item) => item.tourCategoryId)
    .sort()
    .join("|");
}

function destinationsKey(items: TourDestinationResponse[]): string {
  return items
    .map((item) => item.destinationId)
    .sort()
    .join("|");
}

function tagsKey(items: TourTagResponse[]): string {
  return items
    .map((item) => item.tagId)
    .sort()
    .join("|");
}

type TourFormProps =
  | {
      mode: "create";
      tour?: undefined;
    }
  | {
      mode: "edit" | "view";
      tour: TourResponse;
    };

export function TourForm({ mode, tour }: TourFormProps) {
  const nameId = useId();
  const descriptionId = useId();
  const daysId = useId();
  const nightsId = useId();
  const { createTour, isPending: isCreating } = useCreateTour();
  const { updateTour, isPending: isUpdating } = useUpdateTour();

  const isView = mode === "view";
  const isEditingExisting = mode !== "create";
  const tourId = tour?.id ?? "";

  const { canAccessPermission } = useAuthorization();
  const canCreateCategory = canAccessPermission(
    tourCategoryPermissions.create.resource,
    tourCategoryPermissions.create.action,
  );
  const canCreateDestination = canAccessPermission(
    destinationPermissions.create.resource,
    destinationPermissions.create.action,
  );
  const canCreateTag = canAccessPermission(
    tagPermissions.create.resource,
    tagPermissions.create.action,
  );

  const categoriesQuery = useTourCategories(tourId, isEditingExisting);
  const destinationsQuery = useTourDestinations(tourId, isEditingExisting);
  const tagsQuery = useTourTags(tourId, isEditingExisting);

  const { setCategoriesAsync, isPending: isSavingCategories } =
    useSetTourCategories(tourId);
  const { setDestinationsAsync, isPending: isSavingDestinations } =
    useSetTourDestinations(tourId);
  const { setTagsAsync, isPending: isSavingTags } = useSetTourTags(tourId);

  const [categoriesDraft, setCategoriesDraft] = useState<
    TourCategoryLinkResponse[] | null
  >(null);
  const [destinationsDraft, setDestinationsDraft] = useState<
    TourDestinationResponse[] | null
  >(null);
  const [tagsDraft, setTagsDraft] = useState<TourTagResponse[] | null>(null);

  const serverCategories = useMemo(
    () => categoriesQuery.data ?? [],
    [categoriesQuery.data],
  );
  const serverDestinations = useMemo(
    () => destinationsQuery.data ?? [],
    [destinationsQuery.data],
  );
  const serverTags = useMemo(() => tagsQuery.data ?? [], [tagsQuery.data]);

  const categories = categoriesDraft ?? serverCategories;
  const destinations = destinationsDraft ?? serverDestinations;
  const tags = tagsDraft ?? serverTags;

  const isCategoriesDirty =
    categoriesDraft !== null &&
    categoriesKey(categoriesDraft) !== categoriesKey(serverCategories);
  const isDestinationsDirty =
    destinationsDraft !== null &&
    destinationsKey(destinationsDraft) !== destinationsKey(serverDestinations);
  const isTagsDirty =
    tagsDraft !== null && tagsKey(tagsDraft) !== tagsKey(serverTags);

  const isClassificationDirty =
    isCategoriesDirty || isDestinationsDirty || isTagsDirty;
  const isClassificationSaving =
    isSavingCategories || isSavingDestinations || isSavingTags;
  const isClassificationLoading =
    isEditingExisting &&
    (categoriesQuery.isLoading ||
      destinationsQuery.isLoading ||
      tagsQuery.isLoading);

  const isPending = isCreating || isUpdating || isClassificationSaving;
  const fieldsDisabled = isPending || isView;

  async function saveClassification() {
    const tasks: Promise<unknown>[] = [];
    if (isCategoriesDirty) {
      tasks.push(
        setCategoriesAsync({
          params: { path: { tourId } },
          body: {
            tourCategoryIds: categories.map((item) => item.tourCategoryId),
          },
        }).then(() => setCategoriesDraft(null)),
      );
    }
    if (isDestinationsDirty) {
      tasks.push(
        setDestinationsAsync({
          params: { path: { tourId } },
          body: {
            destinationIds: destinations.map((item) => item.destinationId),
          },
        }).then(() => setDestinationsDraft(null)),
      );
    }
    if (isTagsDirty) {
      tasks.push(
        setTagsAsync({
          params: { path: { tourId } },
          body: { tagIds: tags.map((item) => item.tagId) },
        }).then(() => setTagsDraft(null)),
      );
    }
    await Promise.allSettled(tasks);
  }

  const form = useForm<TourFormValues>({
    resolver: zodResolver(tourSchema),
    defaultValues:
      mode !== "create" && tour
        ? {
            name: tour.name ?? "",
            description: tour.description ?? "",
            // El OpenAPI de .NET tipa int32 como integer|string; el form trabaja con number.
            days: Number(tour.days),
            nights: Number(tour.nights),
          }
        : {
            name: "",
            description: "",
            days: 1,
            nights: 0,
          },
  });

  const name = form.watch("name");
  const description = form.watch("description");
  const sourceValues = useMemo(
    () => ({ name, description }),
    [name, description],
  );

  useRegisterUnsavedChanges(
    "datos",
    form.formState.isDirty || isClassificationDirty,
  );

  return (
    <EntityI18nProvider
      entityType="Tour"
      entityId={tour?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createTour({ body: toCreateTourBody(values) });
            return;
          }
          if (mode === "view") return;
          if (form.formState.isDirty) {
            updateTour(
              {
                params: { path: { tourId: tour.id } },
                body: toUpdateTourBody(values),
              },
              {
                onSuccess: () => {
                  form.reset(values);
                },
              },
            );
          }
          if (isClassificationDirty) {
            void saveClassification();
          }
        })}
        noValidate
      >
        <FormLayout>
          <FormRow>
            <FormSection
              title="Detalles"
              description="El nombre y la descripción se cargan acá en español. Las traducciones a otros idiomas se cargan con el botón «Traducir para la web»."
            >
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
                        placeholder="Ej. Machu Picchu Clásico"
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        autoComplete="off"
                        maxLength={TEXT_MAX_LENGTH}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />

                <Controller
                  name="description"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <TranslatableFieldLabel htmlFor={descriptionId}>
                        Descripción
                      </TranslatableFieldLabel>
                      <Textarea
                        {...field}
                        value={field.value ?? ""}
                        id={descriptionId}
                        placeholder="Recorrido, puntos destacados, qué incluye…"
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        rows={5}
                        maxLength={TEXT_MAX_LENGTH}
                      />
                      <FieldDescription>
                        Opcional. Si la dejas vacía, se borra la descripción
                        existente.
                      </FieldDescription>
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />

                <EntityTranslationsTrigger />
              </FieldGroup>
            </FormSection>

            <FormSection title="Duración">
              <FieldGroup>
                <Controller
                  name="days"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={daysId}>Días</FieldLabel>
                      <Input
                        {...field}
                        id={daysId}
                        type="number"
                        min={1}
                        step={1}
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        autoComplete="off"
                        value={Number.isNaN(field.value) ? "" : field.value}
                        onChange={(event) => {
                          field.onChange(
                            event.target.value === ""
                              ? Number.NaN
                              : event.target.valueAsNumber,
                          );
                        }}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />

                <Controller
                  name="nights"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={nightsId}>Noches</FieldLabel>
                      <Input
                        {...field}
                        id={nightsId}
                        type="number"
                        min={0}
                        step={1}
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        autoComplete="off"
                        value={Number.isNaN(field.value) ? "" : field.value}
                        onChange={(event) => {
                          field.onChange(
                            event.target.value === ""
                              ? Number.NaN
                              : event.target.valueAsNumber,
                          );
                        }}
                      />
                      <FieldDescription>
                        Un full day lleva 0 noches.
                      </FieldDescription>
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </FieldGroup>
            </FormSection>
          </FormRow>

          {isEditingExisting ? (
            <FormBand
              title="Etiquetas"
              description="Categorías, destinos y palabras clave para buscar y filtrar el catálogo."
            >
              {isClassificationLoading ? (
                <div className="flex items-center justify-center py-8">
                  <Spinner className="size-6" />
                </div>
              ) : (
                <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
                  <Field>
                    <CatalogTagsField
                      catalog="categories"
                      fieldLabel="Categorías"
                      items={categories.map((item) => ({
                        id: item.tourCategoryId,
                        name: item.name,
                      }))}
                      disabled={fieldsDisabled}
                      canCreate={canCreateCategory}
                      placeholder="Trekking, cultural, aventura…"
                      onAdd={(item: PickerItem) =>
                        setCategoriesDraft([
                          ...categories,
                          { tourCategoryId: item.id, name: item.name },
                        ])
                      }
                      onRemove={(id) =>
                        setCategoriesDraft(
                          categories.filter(
                            (item) => item.tourCategoryId !== id,
                          ),
                        )
                      }
                    />
                  </Field>

                  <Field>
                    <CatalogTagsField
                      catalog="destinations"
                      fieldLabel="Destinos"
                      items={destinations.map((item) => ({
                        id: item.destinationId,
                        name: item.name,
                      }))}
                      disabled={fieldsDisabled}
                      canCreate={canCreateDestination}
                      placeholder="Cusco, Valle Sagrado…"
                      onAdd={(item: PickerItem) =>
                        setDestinationsDraft([
                          ...destinations,
                          { destinationId: item.id, name: item.name },
                        ])
                      }
                      onRemove={(id) =>
                        setDestinationsDraft(
                          destinations.filter(
                            (item) => item.destinationId !== id,
                          ),
                        )
                      }
                    />
                  </Field>

                  <Field>
                    <CatalogTagsField
                      catalog="tags"
                      fieldLabel="Palabras clave"
                      items={tags.map((item) => ({
                        id: item.tagId,
                        name: item.name,
                      }))}
                      disabled={fieldsDisabled}
                      canCreate={canCreateTag}
                      placeholder="Apto niños, romántico…"
                      onAdd={(item: PickerItem) =>
                        setTagsDraft([
                          ...tags,
                          { tagId: item.id, name: item.name },
                        ])
                      }
                      onRemove={(id) =>
                        setTagsDraft(tags.filter((item) => item.tagId !== id))
                      }
                    />
                  </Field>
                </div>
              )}
            </FormBand>
          ) : null}

          <FormPageActions
            listHref="/tours"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty || isClassificationDirty}
            submitLabel={mode === "create" ? "Crear tour" : "Guardar cambios"}
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
