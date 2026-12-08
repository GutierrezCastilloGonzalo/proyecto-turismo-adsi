"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { addYears, format, isValid, parse, startOfDay } from "date-fns";
import { useEffect, useState } from "react";
import { Controller, useForm } from "react-hook-form";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { FormLayout, FormSection } from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { Calendar } from "@/components/ui/calendar";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { PhoneInput } from "@/components/ui/phone-input";
import { Switch } from "@/components/ui/switch";
import { useAuthorization } from "@/hooks/use-authorization";
import { useCustomersSearch } from "@/hooks/use-customers-search";
import { useLanguagesSearch } from "@/hooks/use-languages-search";
import { useMySeller } from "@/hooks/use-my-seller";
import { useSellersSearch } from "@/hooks/use-sellers-search";
import { DATE_LOCALE } from "@/lib/date";
import { useCreateBooking } from "../_hooks/use-bookings";
import {
  type BookingFormValues,
  bookingSchema,
  toCreateBookingBody,
} from "../_schemas/booking-schema";

const EMPTY_VALUES: BookingFormValues = {
  name: "",
  customerMode: "new",
  customerId: "",
  sellerId: "",
  newCustomerName: "",
  newCustomerEmail: "",
  newCustomerPhone: "",
  paxCount: 1,
  languageId: "",
  travelDate: "",
  currencyId: "",
};

function parseISO(value: string): Date | undefined {
  if (!value) return undefined;
  const d = parse(value, "yyyy-MM-dd", new Date());
  return isValid(d) ? d : undefined;
}

/**
 * Crear cotización: el cliente primero (izquierda) y la fecha tentativa en
 * calendario visible (derecha). Sin nombre ni vendedor editable: el nombre
 * aparece con la primera línea y el vendedor siempre eres tú.
 */
export function BookingCreateForm() {
  const { createBookingAsync, isPending } = useCreateBooking();
  const { isSuperAdmin } = useAuthorization();

  const customerSearch = useCustomersSearch({});
  const languageSearch = useLanguagesSearch({});
  const sellersSearch = useSellersSearch({ enabled: isSuperAdmin });
  const mySellerQuery = useMySeller(true);

  const form = useForm<BookingFormValues>({
    resolver: zodResolver(bookingSchema),
    defaultValues: EMPTY_VALUES,
  });

  const customerMode = form.watch("customerMode");
  const travelDate = form.watch("travelDate");
  const [month, setMonth] = useState<Date>(new Date());

  useEffect(() => {
    if (mySellerQuery.data?.id && !form.getValues("sellerId")) {
      form.setValue("sellerId", mySellerQuery.data.id);
    }
  }, [mySellerQuery.data?.id, form]);

  useEffect(() => {
    const d = parseISO(travelDate);
    if (d) setMonth(d);
  }, [travelDate]);

  return (
    <form
      onSubmit={form.handleSubmit((v) =>
        createBookingAsync(toCreateBookingBody(v)),
      )}
    >
      <FormLayout>
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-3">
          <FormSection title="Cliente" className="lg:col-span-2">
            <div className="flex items-center gap-3">
              <span
                className={`text-sm ${customerMode === "existing" ? "font-semibold" : "text-muted-foreground"}`}
              >
                Existente
              </span>
              <Controller
                name="customerMode"
                control={form.control}
                render={({ field }) => (
                  <Switch
                    checked={field.value === "new"}
                    onCheckedChange={(v) =>
                      field.onChange(v ? "new" : "existing")
                    }
                    aria-label="Cliente nuevo o existente"
                  />
                )}
              />
              <span
                className={`text-sm ${customerMode === "new" ? "font-semibold" : "text-muted-foreground"}`}
              >
                Nuevo
              </span>
            </div>

            {customerMode === "existing" ? (
              <Controller
                name="customerId"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel>Nombres y apellidos</FieldLabel>
                    <AsyncSearchPicker
                      value={field.value || null}
                      onValueChange={(id) => field.onChange(id ?? "")}
                      items={customerSearch.items}
                      onSearchChange={customerSearch.onSearchChange}
                      onLoadMore={() => void customerSearch.fetchNextPage()}
                      hasNextPage={customerSearch.hasNextPage}
                      isLoading={customerSearch.isLoading}
                      isFetchingNextPage={customerSearch.isFetchingNextPage}
                      selectedLabel={
                        customerSearch.items.find((i) => i.id === field.value)
                          ?.label
                      }
                      placeholder="Escribe para buscar…"
                      allowClear={false}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            ) : (
              <>
                <Controller
                  name="newCustomerName"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel>Nombres y apellidos</FieldLabel>
                      <Input
                        {...field}
                        placeholder="Nombres y apellidos"
                        maxLength={255}
                        autoFocus
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
                <div className="grid grid-cols-2 gap-4">
                  <Controller
                    name="newCustomerEmail"
                    control={form.control}
                    render={({ field, fieldState }) => (
                      <Field data-invalid={fieldState.invalid}>
                        <FieldLabel>Correo</FieldLabel>
                        <Input
                          {...field}
                          type="email"
                          placeholder="cliente@correo.com"
                          aria-invalid={fieldState.invalid}
                        />
                        {fieldState.invalid ? (
                          <FieldError errors={[fieldState.error]} />
                        ) : null}
                      </Field>
                    )}
                  />
                  <Controller
                    name="newCustomerPhone"
                    control={form.control}
                    render={({ field, fieldState }) => (
                      <Field data-invalid={fieldState.invalid}>
                        <FieldLabel>Teléfono</FieldLabel>
                        <PhoneInput
                          placeholder="999 888 777"
                          defaultCountry="PE"
                          countryCallingCodeEditable={false}
                          value={field.value || undefined}
                          onChange={(v) => field.onChange(v ?? "")}
                          onBlur={field.onBlur}
                          name={field.name}
                          aria-invalid={fieldState.invalid}
                        />
                        {fieldState.invalid ? (
                          <FieldError errors={[fieldState.error]} />
                        ) : null}
                      </Field>
                    )}
                  />
                </div>
                <FieldDescription>
                  Si el correo ya existe te avisaremos para usar ese cliente.
                </FieldDescription>
              </>
            )}

            <div className="flex items-start gap-4">
              <div className="w-20 shrink-0">
                <Controller
                  name="paxCount"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel>Pasajeros</FieldLabel>
                      <Input
                        type="number"
                        min={1}
                        step={1}
                        value={field.value}
                        onChange={(e) => field.onChange(e.target.valueAsNumber)}
                        onBlur={field.onBlur}
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
              <div className="min-w-0 flex-1">
                <Controller
                  name="currencyId"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field
                      data-invalid={fieldState.invalid}
                      className="[&_button]:h-8"
                    >
                      <FieldLabel>Moneda</FieldLabel>
                      <CurrencySearchField
                        label=""
                        noLabel
                        value={field.value || null}
                        onValueChange={(id) => field.onChange(id ?? "")}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
              <div className="min-w-0 flex-1">
                <Controller
                  name="languageId"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel>Idioma</FieldLabel>
                      <AsyncSearchPicker
                        value={field.value || null}
                        onValueChange={(id) => field.onChange(id ?? "")}
                        items={languageSearch.items}
                        onSearchChange={languageSearch.onSearchChange}
                        onLoadMore={() => void languageSearch.fetchNextPage()}
                        hasNextPage={languageSearch.hasNextPage}
                        isLoading={languageSearch.isLoading}
                        isFetchingNextPage={languageSearch.isFetchingNextPage}
                        selectedLabel={
                          languageSearch.items.find((i) => i.id === field.value)
                            ?.label
                        }
                        placeholder="Idioma…"
                        allowClear={false}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
            </div>

            {isSuperAdmin ? (
              <Controller
                name="sellerId"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel>Vendedor</FieldLabel>
                    <AsyncSearchPicker
                      value={field.value || null}
                      onValueChange={(id) => field.onChange(id ?? "")}
                      items={sellersSearch.items}
                      onSearchChange={sellersSearch.onSearchChange}
                      onLoadMore={() => void sellersSearch.fetchNextPage()}
                      hasNextPage={sellersSearch.hasNextPage}
                      isLoading={sellersSearch.isLoading}
                      isFetchingNextPage={sellersSearch.isFetchingNextPage}
                      selectedLabel={
                        sellersSearch.items.find((i) => i.id === field.value)
                          ?.label ??
                        (field.value === mySellerQuery.data?.id
                          ? mySellerQuery.data?.displayName
                          : undefined)
                      }
                      placeholder="Seleccionar vendedor…"
                      allowClear={false}
                    />
                    <FieldDescription>
                      Como administrador puedes asignar la cotización a
                      cualquier asesor.
                    </FieldDescription>
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            ) : (
              <>
                <Field>
                  <FieldLabel>Vendedor</FieldLabel>
                  <Input
                    value={mySellerQuery.data?.displayName ?? ""}
                    disabled
                    placeholder={
                      mySellerQuery.isLoading ? "…" : "Sin perfil de vendedor"
                    }
                  />
                  <FieldDescription>Siempre eres tú.</FieldDescription>
                </Field>
                {!mySellerQuery.isLoading && !mySellerQuery.data ? (
                  <p className="text-sm text-amber-600">
                    Tu usuario no tiene perfil de vendedor vinculado: no podrás
                    crear la cotización hasta que te vinculen desde Asesores.
                  </p>
                ) : null}
              </>
            )}
          </FormSection>

          <FormSection title="Fecha tentativa">
            <Controller
              name="travelDate"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <Calendar
                    mode="single"
                    locale={DATE_LOCALE}
                    selected={parseISO(field.value)}
                    onSelect={(d) =>
                      field.onChange(d ? format(d, "yyyy-MM-dd") : "")
                    }
                    month={month}
                    onMonthChange={setMonth}
                    captionLayout="dropdown"
                    startMonth={startOfDay(new Date())}
                    endMonth={addYears(startOfDay(new Date()), 2)}
                    disabled={{ before: startOfDay(new Date()) }}
                    className="[--cell-size:--spacing(6)] [&_td_button]:h-full [&_td_button]:w-full [&_td_button]:text-xs [&_td_button[data-selected-single=true]]:rounded-(--cell-radius) [&_td_button[data-today=true]]:font-bold [&_td_button[data-today=true]]:ring-2 [&_td_button[data-today=true]]:ring-brand-olive [&_td_button[disabled]]:line-through [&_td_button[disabled]]:opacity-70! [&_td_button:not([disabled]):hover]:bg-brand-olive/15"
                    classNames={{
                      nav: "absolute top-0 right-0 flex items-center gap-1",
                    }}
                  />
                  <div className="mt-2 flex items-center justify-between">
                    <FieldDescription>
                      {field.value
                        ? `Viaje: ${field.value}`
                        : "Sin fecha: la defines antes de confirmar."}
                    </FieldDescription>
                    {field.value ? (
                      <button
                        type="button"
                        className="text-xs text-muted-foreground underline"
                        onClick={() => field.onChange("")}
                      >
                        Quitar
                      </button>
                    ) : null}
                  </div>
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FormSection>
        </div>

        <FormPageActions
          listHref="/bookings"
          variant="flush"
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel="Crear cotización"
        />
      </FormLayout>
    </form>
  );
}
