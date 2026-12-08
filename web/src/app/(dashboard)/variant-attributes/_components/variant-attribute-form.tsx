"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useId, useState } from "react";
import { Controller, useForm } from "react-hook-form";

import {
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import {
  useCreateVariantAttribute,
  useUpdateVariantAttribute,
} from "../_hooks/use-variant-attributes";
import {
  toCodeCase,
  toVariantAttributeBody,
  type VariantAttributeFormValues,
  variantAttributeSchema,
} from "../_schemas/variant-attribute-schema";
import type { VariantAttributeResponse } from "../_types/variant-attribute";

type VariantAttributeFormProps =
  | { mode: "create"; attribute?: undefined }
  | { mode: "edit" | "view"; attribute: VariantAttributeResponse };

export function VariantAttributeForm({
  mode,
  attribute,
}: VariantAttributeFormProps) {
  const router = useRouter();
  const isView = mode === "view";
  const isEdit = mode === "edit";
  // En edición el código ya existe y cambiarlo solo porque alguien corrige una
  // tilde del nombre rompería las referencias; sólo se autocompleta en el alta.
  const [isCodeTouched, setIsCodeTouched] = useState(mode !== "create");

  const nameId = useId();
  const codeId = useId();

  const { createAsync, isPending: isCreating } = useCreateVariantAttribute();
  const { updateAsync, isPending: isUpdating } = useUpdateVariantAttribute();
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<VariantAttributeFormValues>({
    resolver: zodResolver(variantAttributeSchema),
    defaultValues: attribute
      ? { code: attribute.code, name: attribute.name ?? "" }
      : { code: "", name: "" },
  });

  return (
    <form
      onSubmit={form.handleSubmit(async (values) => {
        if (mode === "create") {
          const created = await createAsync(toVariantAttributeBody(values));
          // Recién creado, lo que sigue es cargarle valores: se abre la ficha.
          router.push(`/variant-attributes/${created.id}`);
          return;
        }
        if (mode === "view") return;
        await updateAsync(attribute.id, toVariantAttributeBody(values));
        form.reset(values);
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection
            title="Identificación"
            description="El nombre es lo que ve el asesor; el código es la clave estable que usan los tarifarios."
          >
            <Controller
              name="name"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={nameId}>Nombre</FieldLabel>
                  <Input
                    id={nameId}
                    placeholder="Modalidad"
                    disabled={fieldsDisabled}
                    {...field}
                    onChange={(e) => {
                      field.onChange(e);
                      if (!isCodeTouched) {
                        form.setValue("code", toCodeCase(e.target.value));
                      }
                    }}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="code"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={codeId}>Código</FieldLabel>
                  <Input
                    id={codeId}
                    placeholder="MODALITY"
                    maxLength={50}
                    disabled={fieldsDisabled}
                    {...field}
                    onChange={(e) => {
                      setIsCodeTouched(true);
                      field.onChange(e.target.value.toUpperCase());
                    }}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FormSection>
        </FormRow>

        <FormPageActions
          listHref="/variant-attributes"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={isEdit ? "Guardar cambios" : "Registrar eje"}
        />
      </FormLayout>
    </form>
  );
}
