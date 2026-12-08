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
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useCreateCurrency } from "../_hooks/use-create-currency";
import { useUpdateCurrency } from "../_hooks/use-update-currency";
import {
  type CurrencyFormValues,
  currencySchema,
  toCreateCurrencyBody,
  toUpdateCurrencyBody,
} from "../_schemas/currency-schema";
import type { CurrencyResponse } from "../_types/currency";

type CurrencyFormProps =
  | {
      mode: "create";
      currency?: undefined;
    }
  | {
      mode: "edit" | "view";
      currency: CurrencyResponse;
    };

export function CurrencyForm({ mode, currency }: CurrencyFormProps) {
  const codeId = useId();
  const nameId = useId();
  const symbolId = useId();
  const { createCurrency, isPending: isCreating } = useCreateCurrency();
  const { updateCurrency, isPending: isUpdating } = useUpdateCurrency();

  const isView = mode === "view";
  const isEdit = mode === "edit" || mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;
  const codeDisabled = fieldsDisabled || isEdit;

  const form = useForm<CurrencyFormValues>({
    resolver: zodResolver(currencySchema),
    defaultValues:
      mode !== "create" && currency
        ? {
            code: currency.code,
            name: currency.name ?? currency.officialName,
            symbol: currency.symbol,
          }
        : {
            code: "",
            name: "",
            symbol: "",
          },
  });

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createCurrency({ body: toCreateCurrencyBody(values) });
          return;
        }
        if (mode === "view") return;
        updateCurrency(
          {
            params: { path: { currencyId: currency.id } },
            body: toUpdateCurrencyBody(values),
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
          <FormSection
            title="Identificación"
            description="Código oficial ISO 4217 y denominación de la divisa."
          >
            <FieldGroup>
              <Controller
                name="code"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={codeId}>Código ISO</FieldLabel>
                    <Input
                      {...field}
                      id={codeId}
                      placeholder="Ej. PEN"
                      aria-invalid={fieldState.invalid}
                      disabled={codeDisabled}
                      autoComplete="off"
                      maxLength={3}
                      className="uppercase"
                      onChange={(event) => {
                        field.onChange(event.target.value.toUpperCase());
                      }}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={nameId}>Nombre</FieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder="Ej. Sol peruano"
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
          <FormSection
            title="Símbolo y Formato"
            description="Representación visual de la moneda en montos y cotizaciones."
          >
            <Controller
              name="symbol"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={symbolId}>Símbolo monetario</FieldLabel>
                  <Input
                    {...field}
                    id={symbolId}
                    placeholder="Ej. S/"
                    aria-invalid={fieldState.invalid}
                    disabled={fieldsDisabled}
                    autoComplete="off"
                    maxLength={5}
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
          listHref="/exchange-rates/currencies"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={mode === "create" ? "Crear moneda" : "Guardar cambios"}
        />
      </FormLayout>
    </form>
  );
}
