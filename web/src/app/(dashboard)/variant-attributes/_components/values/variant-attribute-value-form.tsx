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
  useCreateVariantAttributeValue,
  useUpdateVariantAttributeValue,
} from "../../_hooks/use-variant-attribute-values";
import {
  toCodeCase,
  toVariantAttributeBody,
  type VariantAttributeFormValues,
  variantAttributeSchema,
} from "../../_schemas/variant-attribute-schema";
import type { VariantAttributeValueResponse } from "../../_types/variant-attribute";

type Props = {
  attributeId: string;
} & (
  | { mode: "create"; value?: undefined }
  | { mode: "edit" | "view"; value: VariantAttributeValueResponse }
);

export function VariantAttributeValueForm({ attributeId, mode, value }: Props) {
  const router = useRouter();
  const isView = mode === "view";
  const isEdit = mode === "edit";
  const [isCodeTouched, setIsCodeTouched] = useState(mode !== "create");
  const listHref = `/variant-attributes/${attributeId}`;

  const nameId = useId();
  const codeId = useId();

  const { createAsync, isPending: isCreating } =
    useCreateVariantAttributeValue(attributeId);
  const { updateAsync, isPending: isUpdating } =
    useUpdateVariantAttributeValue();
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<VariantAttributeFormValues>({
    resolver: zodResolver(variantAttributeSchema),
    defaultValues: value
      ? { code: value.code, name: value.name ?? "" }
      : { code: "", name: "" },
  });

  return (
    <form
      onSubmit={form.handleSubmit(async (values) => {
        if (mode === "create") {
          await createAsync(toVariantAttributeBody(values));
          router.push(listHref);
          return;
        }
        if (mode === "view") return;
        await updateAsync(value.id, toVariantAttributeBody(values));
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
                    placeholder="Compartido"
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
                    placeholder="SHARED"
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
          listHref={listHref}
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={isEdit ? "Guardar cambios" : "Registrar valor"}
        />
      </FormLayout>
    </form>
  );
}
