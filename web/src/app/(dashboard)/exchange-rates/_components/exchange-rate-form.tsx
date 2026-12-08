"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useSearchParams } from "next/navigation";
import { useEffect, useId } from "react";
import { Controller, useForm } from "react-hook-form";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import {
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { DatePickerField } from "@/components/ui/date-picker-field";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { backend } from "@/lib/api";
import { todayLocalISO } from "@/lib/date";
import { formatRateLine } from "@/lib/exchange-rate-display";

import { useCreateExchangeRate } from "../_hooks/use-create-exchange-rate";
import { useUpdateExchangeRate } from "../_hooks/use-update-exchange-rate";
import {
  type CreateExchangeRateFormValues,
  createExchangeRateSchema,
  toCreateExchangeRateBody,
  toUpdateExchangeRateBody,
} from "../_schemas/exchange-rate.schema";
import type { ExchangeRateResponse } from "../_types/exchange-rate";

type ExchangeRateFormProps =
  | {
      mode: "create";
      exchangeRate?: undefined;
    }
  | {
      mode: "edit" | "view";
      exchangeRate: ExchangeRateResponse;
    };

/** Resuelve el id de una moneda por código, para preseleccionar USD/PEN al crear. */
function useDefaultCurrencyId(code: string, enabled: boolean) {
  const query = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: { query: { Page: 1, PageSize: 1, Search: code, IsActive: true } },
    },
    { enabled },
  );
  return query.data?.items?.[0]?.id;
}

export function ExchangeRateForm({
  mode,
  exchangeRate,
}: ExchangeRateFormProps) {
  const rateDateId = useId();
  const buyRateId = useId();
  const sellRateId = useId();

  const { createExchangeRate, isPending: isCreating } = useCreateExchangeRate();
  const { updateExchangeRate, isPending: isUpdating } = useUpdateExchangeRate();

  const isView = mode === "view";
  const isEdit = mode === "edit" || mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;
  const pairDisabled = fieldsDisabled || isEdit;

  const form = useForm<CreateExchangeRateFormValues>({
    resolver: zodResolver(createExchangeRateSchema),
    defaultValues:
      mode !== "create" && exchangeRate
        ? {
            rateDate: exchangeRate.rateDate,
            baseCurrencyId: exchangeRate.baseCurrencyId,
            targetCurrencyId: exchangeRate.targetCurrencyId,
            buyRate: Number(exchangeRate.buyRate),
            sellRate: Number(exchangeRate.sellRate),
          }
        : {
            rateDate: todayLocalISO(),
            baseCurrencyId: "",
            targetCurrencyId: "",
            buyRate: undefined as unknown as number,
            sellRate: undefined as unknown as number,
          },
  });

  // Preseleccionar par por defecto en modo create: el que venga en la URL (ej. desde el aviso
  // de "falta tipo de cambio" del precio base calculado) o, si no hay, USD/PEN.
  const searchParams = useSearchParams();
  const defaultBaseCode = searchParams.get("baseCurrencyCode") || "USD";
  const defaultTargetCode = searchParams.get("targetCurrencyCode") || "PEN";

  const wantsDefaultBase = mode === "create" && !form.watch("baseCurrencyId");
  const wantsDefaultTarget =
    mode === "create" && !form.watch("targetCurrencyId");
  const defaultBaseId = useDefaultCurrencyId(defaultBaseCode, wantsDefaultBase);
  const defaultTargetId = useDefaultCurrencyId(
    defaultTargetCode,
    wantsDefaultTarget,
  );

  useEffect(() => {
    if (wantsDefaultBase && defaultBaseId) {
      form.setValue("baseCurrencyId", defaultBaseId, { shouldValidate: true });
    }
  }, [wantsDefaultBase, defaultBaseId, form]);

  useEffect(() => {
    if (wantsDefaultTarget && defaultTargetId) {
      form.setValue("targetCurrencyId", defaultTargetId, {
        shouldValidate: true,
      });
    }
  }, [wantsDefaultTarget, defaultTargetId, form]);

  const watchedBuy = form.watch("buyRate");
  const watchedSell = form.watch("sellRate");
  const spread =
    typeof watchedBuy === "number" &&
    typeof watchedSell === "number" &&
    !Number.isNaN(watchedBuy) &&
    !Number.isNaN(watchedSell)
      ? watchedSell - watchedBuy
      : null;

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createExchangeRate({ body: toCreateExchangeRateBody(values) });
          return;
        }
        if (mode === "view") return;
        updateExchangeRate(
          {
            params: {
              path: { exchangeRateId: exchangeRate.id },
            },
            body: toUpdateExchangeRateBody(values),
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
            title="Vigencia y Divisas"
            description={
              isEdit
                ? "El par de monedas y la fecha de vigencia son fijos para este registro."
                : "Fecha de aplicación del tipo de cambio y par de monedas"
            }
          >
            <FieldGroup>
              <Controller
                name="rateDate"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={rateDateId}>
                      Fecha de Vigencia
                    </FieldLabel>
                    <DatePickerField
                      id={rateDateId}
                      value={field.value}
                      onChange={field.onChange}
                      disabled={pairDisabled}
                      placeholder="Seleccionar fecha"
                      endMonth={new Date()}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />

              <div className="grid grid-cols-1 gap-4 @lg/main:grid-cols-2">
                <Controller
                  name="baseCurrencyId"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <CurrencySearchField
                        label="Moneda Base (Origen)"
                        value={field.value || null}
                        onValueChange={(id) => field.onChange(id ?? "")}
                        placeholder="Selecciona moneda base"
                        disabled={pairDisabled}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />

                <Controller
                  name="targetCurrencyId"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <CurrencySearchField
                        label="Moneda Destino"
                        value={field.value || null}
                        onValueChange={(id) => field.onChange(id ?? "")}
                        placeholder="Selecciona moneda destino"
                        disabled={pairDisabled}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
            </FieldGroup>
          </FormSection>

          <FormSection
            title="Tasas de Cambio"
            description="Precios fijados para compra y venta de la divisa"
          >
            <FieldGroup>
              <div className="grid grid-cols-1 gap-4 @lg/main:grid-cols-2">
                <Controller
                  name="buyRate"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={buyRateId}>Precio Compra</FieldLabel>
                      <Input
                        {...field}
                        id={buyRateId}
                        type="number"
                        step="0.0001"
                        min="0"
                        placeholder="Ej. 3.7500"
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        value={
                          field.value === undefined || Number.isNaN(field.value)
                            ? ""
                            : field.value
                        }
                        onChange={(event) => {
                          const val = event.target.value;
                          field.onChange(
                            val === "" ? undefined : Number.parseFloat(val),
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
                  name="sellRate"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={sellRateId}>Precio Venta</FieldLabel>
                      <Input
                        {...field}
                        id={sellRateId}
                        type="number"
                        step="0.0001"
                        min="0"
                        placeholder="Ej. 3.7800"
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        value={
                          field.value === undefined || Number.isNaN(field.value)
                            ? ""
                            : field.value
                        }
                        onChange={(event) => {
                          const val = event.target.value;
                          field.onChange(
                            val === "" ? undefined : Number.parseFloat(val),
                          );
                        }}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>

              {spread !== null ? (
                <div className="rounded-xl border bg-muted/40 p-3 text-xs flex items-center justify-between">
                  <span className="text-muted-foreground font-medium">
                    Margen Comercial (Spread):
                  </span>
                  <span className="font-mono font-semibold text-foreground">
                    {spread >= 0 ? `+${spread.toFixed(4)}` : spread.toFixed(4)}
                  </span>
                </div>
              ) : null}
              {spread !== null && spread < 0 ? (
                <p className="rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-xs text-amber-700 dark:text-amber-300">
                  Spread negativo: la venta está por debajo de la compra. Revisa
                  que el par no esté invertido.
                </p>
              ) : null}
              <RatePreview
                baseCurrencyId={form.watch("baseCurrencyId") ?? ""}
                targetCurrencyId={form.watch("targetCurrencyId") ?? ""}
                buyRate={watchedBuy}
                sellRate={watchedSell}
              />
            </FieldGroup>
          </FormSection>
        </FormRow>

        <FormPageActions
          listHref="/exchange-rates"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={
            mode === "create" ? "Registrar tipo de cambio" : "Guardar cambios"
          }
        />
      </FormLayout>
    </form>
  );
}

/** Cómo se lee el par con las tasas de compra y venta (se actualiza al tipear). */
function RatePreview({
  baseCurrencyId,
  targetCurrencyId,
  buyRate,
  sellRate,
}: {
  baseCurrencyId: string;
  targetCurrencyId: string;
  buyRate: number | undefined;
  sellRate: number | undefined;
}) {
  const hasPair = Boolean(baseCurrencyId && targetCurrencyId);
  const currencies = backend.useQuery(
    "get",
    "/api/currencies",
    { params: { query: { Page: 1, PageSize: 1000, IsActive: true } } },
    { enabled: hasPair },
  );
  if (!hasPair) return null;

  const items = currencies.data?.items ?? [];
  const base = items.find((c) => c.id === baseCurrencyId)?.code;
  const target = items.find((c) => c.id === targetCurrencyId)?.code;

  if (currencies.isLoading) {
    return (
      <p className="rounded-xl border bg-muted/40 p-3 font-mono text-xs text-muted-foreground">
        Buscando monedas…
      </p>
    );
  }
  if (!base || !target) {
    return (
      <p className="rounded-xl border border-amber-500/30 bg-amber-500/10 p-3 text-xs text-amber-700 dark:text-amber-300">
        No se pudo resolver el par de monedas elegido. Revisa las monedas
        seleccionadas.
      </p>
    );
  }

  const buyLine =
    typeof buyRate === "number" ? formatRateLine(base, target, buyRate) : "";
  const sellLine =
    typeof sellRate === "number" ? formatRateLine(base, target, sellRate) : "";
  if (!buyLine && !sellLine) return null;
  return (
    <div className="rounded-xl border bg-muted/40 p-3 font-mono text-xs text-muted-foreground">
      <p>
        Compra:{" "}
        <span className="font-semibold text-foreground">{buyLine || "—"}</span>
      </p>
      <p>
        Venta:{" "}
        <span className="font-semibold text-foreground">{sellLine || "—"}</span>
      </p>
    </div>
  );
}
