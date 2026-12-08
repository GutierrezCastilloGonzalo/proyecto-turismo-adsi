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
import ColorPicker from "@/components/ui/color-picker";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";

import { useCreateSupplierCategory } from "../_hooks/use-create-supplier-category";
import { useUpdateSupplierCategory } from "../_hooks/use-update-supplier-category";
import {
  type SupplierCategoryFormValues,
  supplierCategorySchema,
  toCreateSupplierCategoryBody,
  toUpdateSupplierCategoryBody,
} from "../_schemas/supplier-category-schema";
import type { SupplierCategoryResponse } from "../_types/supplier-category";

type SupplierCategoryFormProps =
  | { mode: "create"; supplierCategory?: undefined }
  | {
      mode: "edit" | "view";
      supplierCategory: SupplierCategoryResponse;
    };

export function SupplierCategoryForm({
  mode,
  supplierCategory,
}: SupplierCategoryFormProps) {
  const nameId = useId();
  const colorHexId = useId();
  const { createSupplierCategory, isPending: isCreating } =
    useCreateSupplierCategory();
  const { updateSupplierCategory, isPending: isUpdating } =
    useUpdateSupplierCategory();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<SupplierCategoryFormValues>({
    resolver: zodResolver(supplierCategorySchema),
    defaultValues:
      mode !== "create" && supplierCategory
        ? {
            name: supplierCategory.name,
            colorHex: supplierCategory.colorHex ?? "",
          }
        : { name: "", colorHex: "" },
  });

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createSupplierCategory({
            body: toCreateSupplierCategoryBody(values),
          });
          return;
        }
        if (mode === "view") return;
        updateSupplierCategory(
          {
            params: {
              path: { supplierCategoryId: supplierCategory.id },
            },
            body: toUpdateSupplierCategoryBody(values),
          },
          { onSuccess: () => form.reset(values) },
        );
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection
            title="Identificación"
            description="Nombre de la categoría de proveedores."
          >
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
                      placeholder="Ej. Transporte"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="off"
                      maxLength={150}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>
          </FormSection>
          <FormSection
            title="Color distintivo"
            description="Color para badges y filtros en el directorio (opcional)."
          >
            <FieldGroup>
              <Controller
                name="colorHex"
                control={form.control}
                render={({ field, fieldState }) => {
                  const value = field.value ?? "";
                  return (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={colorHexId}>
                        Código hexadecimal
                      </FieldLabel>
                      <InputGroup>
                        <InputGroupInput
                          ref={field.ref}
                          id={colorHexId}
                          name={field.name}
                          value={value}
                          onBlur={field.onBlur}
                          onChange={field.onChange}
                          placeholder="#1C4E47"
                          aria-invalid={fieldState.invalid}
                          disabled={fieldsDisabled}
                          autoComplete="off"
                          maxLength={7}
                          className="font-mono"
                        />
                        <InputGroupAddon align="inline-end">
                          <ColorPicker
                            value={value}
                            onChange={(color) =>
                              field.onChange(color.slice(0, 7))
                            }
                            disabled={fieldsDisabled}
                          >
                            <span
                              className="block size-5 rounded-full border border-border shadow-xs transition-transform hover:scale-110"
                              style={{
                                backgroundColor: /^#[0-9A-Fa-f]{6}$/.test(value)
                                  ? value
                                  : "transparent",
                              }}
                            >
                              <span className="sr-only">Seleccionar color</span>
                            </span>
                          </ColorPicker>
                        </InputGroupAddon>
                      </InputGroup>
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  );
                }}
              />
            </FieldGroup>
          </FormSection>
        </FormRow>

        <FormPageActions
          listHref="/suppliers/categories"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={
            mode === "create" ? "Crear categoría" : "Guardar cambios"
          }
        />
      </FormLayout>
    </form>
  );
}
