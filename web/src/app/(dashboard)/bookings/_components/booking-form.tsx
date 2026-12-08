"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { addYears, format, isValid, parse, startOfDay } from "date-fns";
import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";
import { Controller, useForm } from "react-hook-form";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { FormLayout, FormSection } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { DatePickerField } from "@/components/ui/date-picker-field";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Switch } from "@/components/ui/switch";
import { useCustomersSearch } from "@/hooks/use-customers-search";
import { useLanguagesSearch } from "@/hooks/use-languages-search";
import { backend } from "@/lib/api";
import { DATE_LOCALE } from "@/lib/date";
import { useUpdateBooking } from "../_hooks/use-bookings";
import {
  type BookingFormValues,
  bookingSchema,
  toUpdateBookingBody,
} from "../_schemas/booking-schema";
import type { BookingResponse } from "../_types/booking";

type Props = {
  mode: "edit" | "view";
  booking?: BookingResponse | null;
};

const EMPTY_VALUES: BookingFormValues = {
  name: "",
  customerMode: "existing",
  customerId: "",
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
 * Ficha en dos columnas como en crear: cliente (con toggle existente/nuevo)
 * a la izquierda y fecha tentativa en calendario a la derecha. El nombre
 * aparece con la primera línea de tour; el vendedor es texto fijo.
 */
export function BookingForm({ mode, booking }: Props) {
  const dateId = useId();
  const nameId = useId();
  const isView = mode === "view";
  const isEditing = mode === "edit";

  const { updateBookingAsync, isPending } = useUpdateBooking(booking?.id ?? "");

  const customerSearch = useCustomersSearch({ enabled: !isView });
  const languageSearch = useLanguagesSearch({ enabled: !isView });

  const form = useForm<BookingFormValues>({
    resolver: zodResolver(bookingSchema),
    defaultValues: EMPTY_VALUES,
  });

  const customerMode = form.watch("customerMode");
  const travelDate = form.watch("travelDate");
  const [month, setMonth] = useState<Date>(new Date());

  useEffect(() => {
    if (booking) {
      form.reset({
        name: booking.nameIsCustom ? booking.name : "",
        customerMode: "existing",
        customerId: booking.customerId,
        newCustomerName: "",
        newCustomerEmail: "",
        newCustomerPhone: "",
        paxCount: Number(booking.paxCount ?? 1),
        languageId: booking.languageId,
        travelDate: booking.travelDate ?? "",
        currencyId: form.getValues("currencyId"),
      });
      const d = parseISO(booking.travelDate ?? "");
      if (d) setMonth(d);
    } else {
      form.reset(EMPTY_VALUES);
    }
    // Solo al cambiar de reserva — currencyId se resuelve aparte (ver abajo).
  }, [booking?.id]);

  // El backend guarda mainCurrency como código ISO (sin FK) — hay que resolver
  // el Guid de esa moneda para poder preseleccionarla en el picker.
  const mainCurrencyQuery = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: {
        query: {
          Page: 1,
          PageSize: 5,
          Search: booking?.mainCurrency,
          IsActive: true,
        },
      },
    },
    {
      enabled: Boolean(booking?.mainCurrency) && !form.getValues("currencyId"),
    },
  );

  useEffect(() => {
    if (!booking?.mainCurrency || form.getValues("currencyId")) return;
    const match = mainCurrencyQuery.data?.items?.find(
      (c) => c.code === booking.mainCurrency,
    );
    if (match) form.setValue("currencyId", match.id);
  }, [mainCurrencyQuery.data, booking?.mainCurrency]);

  useEffect(() => {
    const d = parseISO(travelDate);
    if (d) setMonth(d);
  }, [travelDate]);

  const handleSubmit = async (values: BookingFormValues) => {
    if (isEditing && booking) {
      await updateBookingAsync(toUpdateBookingBody(values));
      form.reset(values);
    }
  };

  const handleDiscard = () => {
    if (booking) {
      form.reset({
        name: booking.nameIsCustom ? booking.name : "",
        customerMode: "existing",
        customerId: booking.customerId,
        newCustomerName: "",
        newCustomerEmail: "",
        newCustomerPhone: "",
        paxCount: Number(booking.paxCount ?? 1),
        languageId: booking.languageId,
        travelDate: booking.travelDate ?? "",
        currencyId: form.getValues("currencyId"),
      });
      const d = parseISO(booking.travelDate ?? "");
      if (d) setMonth(d);
    }
  };

  // El nombre aparece con la primera línea de tour (o si ya es personalizado).
  const hasTourLine = booking?.items?.some((i) => i.tourVariantId) ?? false;
  const showNameField =
    isView || (isEditing && (booking?.nameIsCustom || hasTourLine));

  return (
    <form onSubmit={form.handleSubmit(handleSubmit)}>
      <FormLayout>
        {!isView && hasTourLine ? (
          <div
            role="note"
            className="rounded-lg border border-amber-500/40 bg-amber-500/10 px-3 py-2 text-xs text-amber-700 dark:text-amber-400"
          >
            Pasajeros bloqueados: hay tours en el paquete. Quita las líneas para
            cambiarlos.
          </div>
        ) : null}
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-3">
          <FormSection title="Cliente" className="lg:col-span-2">
            {showNameField ? (
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={nameId}>Nombre del paquete</FieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder={
                        booking && !booking.nameIsCustom
                          ? booking.name
                          : "Se arma con los tours que agregues"
                      }
                      maxLength={200}
                      disabled={isView}
                      aria-invalid={fieldState.invalid}
                    />
                    <FieldDescription>
                      Vacío = automático: los tours cotizados unidos por «+».
                    </FieldDescription>
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            ) : null}

            {isEditing ? (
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
            ) : null}

            {customerMode === "existing" || isView ? (
              <Controller
                name="customerId"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel>Cliente</FieldLabel>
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
                        booking?.customerName ??
                        customerSearch.items.find((i) => i.id === field.value)
                          ?.label
                      }
                      placeholder="Buscar cliente por nombre…"
                      allowClear={false}
                      disabled={isView}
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
                        <Input
                          {...field}
                          placeholder="999 888 777"
                          maxLength={50}
                          aria-invalid={fieldState.invalid}
                        />
                        {fieldState.invalid ? (
                          <FieldError errors={[fieldState.error]} />
                        ) : null}
                      </Field>
                    )}
                  />
                </div>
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
                        disabled={isView || hasTourLine}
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
                        disabled={isView}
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
                          booking?.languageName ??
                          languageSearch.items.find((i) => i.id === field.value)
                            ?.label
                        }
                        placeholder="Buscar idioma…"
                        allowClear={false}
                        disabled={isView}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
            </div>

            <Field>
              <FieldLabel>Vendedor</FieldLabel>
              <Input value={booking?.sellerName ?? ""} disabled />
              <FieldDescription>
                No se puede reasignar otro Asesor desde esta vista.
              </FieldDescription>
            </Field>
          </FormSection>

          <FormSection title="Fecha tentativa">
            {isView ? (
              <Controller
                name="travelDate"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <DatePickerField
                      id={dateId}
                      value={field.value}
                      onChange={field.onChange}
                      onBlur={field.onBlur}
                      disabled
                      aria-invalid={fieldState.invalid}
                    />
                  </Field>
                )}
              />
            ) : (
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
            )}
          </FormSection>
        </div>

        {isEditing && form.formState.isDirty ? (
          <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-primary/20 bg-primary/5 px-4 py-3">
            <div className="flex items-center gap-2 text-xs font-medium text-foreground">
              <span className="flex size-2 rounded-full bg-primary" />
              Cambios pendientes en los datos de la venta
            </div>
            <div className="flex items-center gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={isPending}
                onClick={handleDiscard}
              >
                Descartar
              </Button>
              <Button type="submit" size="sm" disabled={isPending}>
                {isPending ? (
                  <Loader2Icon className="size-3.5 animate-spin" />
                ) : null}
                Guardar datos de venta
              </Button>
            </div>
          </div>
        ) : null}
      </FormLayout>
    </form>
  );
}
