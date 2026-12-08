"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useId } from "react";
import { Controller, useForm } from "react-hook-form";

import {
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { AutoComplete, type Option } from "@/components/ui/autocomplete";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import {
  joinLanguageCode,
  LANGUAGE_OPTIONS,
  languageEndonym,
  REGION_OPTIONS,
  splitLanguageCode,
} from "../_constants/bcp47-options";
import { useCreateLanguage } from "../_hooks/use-create-language";
import { useUpdateLanguage } from "../_hooks/use-update-language";
import {
  type LanguageFormValues,
  languageSchema,
  toCreateLanguageBody,
  toUpdateLanguageBody,
} from "../_schemas/language-schema";
import type { LanguageResponse } from "../_types/language";

type LanguageFormProps =
  | {
      mode: "create";
      language?: undefined;
    }
  | {
      mode: "edit" | "view";
      language: LanguageResponse;
    };

export function LanguageForm({ mode, language }: LanguageFormProps) {
  const codeId = useId();
  const regionId = useId();
  const nameId = useId();
  const { createLanguage, isPending: isCreating } = useCreateLanguage();
  const { updateLanguage, isPending: isUpdating } = useUpdateLanguage();

  const isView = mode === "view";
  const isEdit = mode === "edit" || mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;
  // El código es clave de negocio: el backend no lo acepta en Update.
  const codeDisabled = fieldsDisabled || isEdit;

  const form = useForm<LanguageFormValues>({
    resolver: zodResolver(languageSchema),
    defaultValues:
      mode !== "create" && language
        ? {
            code: language.code,
            name: language.name,
          }
        : {
            code: "",
            name: "",
          },
  });

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createLanguage({ body: toCreateLanguageBody(values) });
          return;
        }
        if (mode === "view") return;
        updateLanguage(
          {
            params: { path: { languageId: language.id } },
            body: toUpdateLanguageBody(values),
          },
          {
            onSuccess: () => {
              form.reset(values);
            },
          },
        );
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection title="Idioma">
            <FieldGroup>
              <Controller
                name="code"
                control={form.control}
                render={({ field, fieldState }) => {
                  const [languageSubtag, regionSubtag] = splitLanguageCode(
                    field.value ?? "",
                  );

                  // El código no se escribe: se compone eligiendo idioma y región, que es
                  // exactamente el espacio que acepta el validador del backend
                  // (^[a-z]{2}(-[A-Z]{2})?$). Así no entran códigos inexistentes como 'zz'.
                  function applySubtags(language: string, region: string) {
                    const next = joinLanguageCode(language, region);
                    field.onChange(next);
                    // El nombre se autocompleta con el endónimo, el mismo criterio del seeder
                    // ("Español", "English"), y queda editable.
                    const endonym = languageEndonym(next);
                    if (endonym) form.setValue("name", endonym.slice(0, 50));
                  }

                  if (isEdit) {
                    return (
                      <Field>
                        <FieldLabel htmlFor={codeId}>Código ISO</FieldLabel>
                        <Input
                          id={codeId}
                          value={field.value ?? ""}
                          disabled
                          readOnly
                          className="font-mono"
                        />
                        <FieldDescription>
                          El código es la clave de negocio del idioma y no se
                          puede cambiar después de crearlo.
                        </FieldDescription>
                      </Field>
                    );
                  }

                  return (
                    <>
                      <Field data-invalid={fieldState.invalid}>
                        <FieldLabel htmlFor={codeId}>Idioma</FieldLabel>
                        <AutoComplete<string>
                          options={LANGUAGE_OPTIONS}
                          value={LANGUAGE_OPTIONS.find(
                            (option) => option.value === languageSubtag,
                          )}
                          onValueChange={(option) =>
                            applySubtags(
                              (option as Option<string> | undefined)?.value ??
                                "",
                              regionSubtag,
                            )
                          }
                          disabled={codeDisabled}
                          placeholder="Elige un idioma"
                          searchPlaceholder="Buscar idioma..."
                          emptyMessage="Sin resultados"
                          clearable
                        />
                        <FieldDescription>
                          Lista ISO 639-1 completa. Busca por nombre en español.
                        </FieldDescription>
                        {fieldState.invalid ? (
                          <FieldError errors={[fieldState.error]} />
                        ) : null}
                      </Field>

                      <Field>
                        <FieldLabel htmlFor={regionId}>
                          Región (opcional)
                        </FieldLabel>
                        <AutoComplete<string>
                          options={REGION_OPTIONS}
                          value={REGION_OPTIONS.find(
                            (option) => option.value === regionSubtag,
                          )}
                          onValueChange={(option) =>
                            applySubtags(
                              languageSubtag,
                              (option as Option<string> | undefined)?.value ??
                                "",
                            )
                          }
                          disabled={codeDisabled || !languageSubtag}
                          placeholder="Sin región"
                          searchPlaceholder="Buscar región..."
                          emptyMessage="Sin resultados"
                          clearable
                        />
                        <FieldDescription>
                          Sólo si necesitas distinguir una variante regional. El
                          código resultante es{" "}
                          <span className="font-mono">
                            {field.value || "—"}
                          </span>
                          .
                        </FieldDescription>
                      </Field>
                    </>
                  );
                }}
              />
            </FieldGroup>
          </FormSection>

          <FormSection title="Nombre">
            <FieldGroup>
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={nameId}>Nombre</FieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder="Ej. Español"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="off"
                      maxLength={50}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>
          </FormSection>
        </FormRow>

        <FormPageActions
          listHref="/languages"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={mode === "create" ? "Crear idioma" : "Guardar cambios"}
        />
      </FormLayout>
    </form>
  );
}
