"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon, RefreshCwIcon } from "lucide-react";
import { useEffect, useState } from "react";
import { Controller, useForm } from "react-hook-form";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { useToursSearch } from "@/hooks/use-tours-search";
import type { FetchErrorResponse } from "@/lib/api";

import {
  CombinationPicker,
  optionalLines,
  selectedValueIds,
} from "../../tours/_components/pricing/combination-picker";
import type { RateSyncPair } from "../../tours/_components/pricing/rate-sync-dialog";
import { useTourAttributeLines } from "../../tours/_hooks/use-tour-attribute-lines";
import { useQuoteTourVariant } from "../../tours/_hooks/use-tour-variants";
import { useAddBookingItem } from "../_hooks/use-booking-items";
import {
  type BookingItemFormValues,
  bookingItemSchema,
  EMPTY_BOOKING_ITEM,
  toAddBookingItemBody,
} from "../_schemas/booking-item-schema";
import { BookingRateSyncAllDialog } from "./booking-rate-sync-all-dialog";

export type BookedTour = { id: string; name: string; totalQuantity: number };

type Props = {
  bookingId: string;
  bookedTours: BookedTour[];
  mainCurrency: string;
  /** PAX rector de la cabecera: sugiere la cantidad y avisa si se excede. */
  paxCount: number;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

/**
 * Primero se elige el tour (el paquete puede mezclar varios) y recién ahí la
 * combinación de la variante.
 */
function quoteErrorMessage(error: unknown) {
  const err = error as unknown as FetchErrorResponse;
  return err?.message || "No se pudo cotizar la combinación";
}
export function BookingItemDialog({
  bookingId,
  bookedTours,
  mainCurrency,
  paxCount,
  open,
  onOpenChange,
}: Props) {
  const [tourId, setTourId] = useState("");
  const tourSearch = useToursSearch({ enabled: open });
  const hasTour = Boolean(tourId);

  const lines = useTourAttributeLines(tourId, open && hasTour);
  const { addItemAsync, isPending } = useAddBookingItem(bookingId);
  const {
    quoteAsync,
    data: quote,
    error: quoteError,
    reset: resetQuote,
  } = useQuoteTourVariant(tourId);

  const [selection, setSelection] = useState<Record<string, string>>({});
  const [syncPairs, setSyncPairs] = useState<RateSyncPair[] | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const form = useForm<BookingItemFormValues>({
    resolver: zodResolver(bookingItemSchema),
    defaultValues: EMPTY_BOOKING_ITEM,
  });

  const quantity = form.watch("quantity");
  const optionalValueIds = form.watch("optionalValueIds");

  const lineRows = lines.data ?? [];
  const optional = optionalLines(lineRows);

  const combinationIds = selectedValueIds(lineRows, selection);
  const pax = Number(quantity);

  // Tope duro: lo ya cotizado de este tour + lo nuevo no pasa el PAX.
  const bookedQty =
    bookedTours.find((t) => t.id === tourId)?.totalQuantity ?? 0;
  const maxAllowed = Math.max(0, paxCount - bookedQty);
  const withinTourCap = Number.isInteger(pax) && pax >= 1 && pax <= maxAllowed;

  // La cantidad ES el número de pasajeros, así que cotizar con ella es lo que
  // de verdad se va a cobrar — incluidos los tramos por volumen.
  useEffect(() => {
    if (!open || !hasTour) return;
    // Mientras lines.data todavía no llega no se cotiza; con los ejes ya
    // cargados, cualquier subconjunto cotiza (vacío = base).
    if (lines.isLoading) return;
    // Cualquier subconjunto cotiza (vacío = base): lo no elegido va a base.
    if (!withinTourCap) {
      resetQuote();
      return;
    }
    void quoteAsync({
      tourAttributeValueIds: combinationIds,
      paxCount: pax,
      groupPaxCount: bookedQty + pax,
    });
    // `combinationIds` se recalcula en cada render; su contenido va serializado.
  }, [
    open,
    hasTour,
    lines.isLoading,
    maxAllowed,
    bookedQty,
    pax,
    combinationIds.join(","),
    quoteAsync,
    resetQuote,
  ]);

  const canSubmit = hasTour && withinTourCap && Boolean(quote);

  const close = () => {
    form.reset(EMPTY_BOOKING_ITEM);
    setSelection({});
    setTourId("");
    resetQuote();
    onOpenChange(false);
  };

  // Al abrir, la cantidad sugiere el PAX de la cabecera.
  useEffect(() => {
    if (open) form.setValue("quantity", paxCount);
  }, [open, paxCount, form]);

  const selectTour = (id: string) => {
    setTourId(id);
    // Combinación y cotización pertenecen al tour anterior.
    setSelection({});
    form.setValue("optionalValueIds", []);
    resetQuote();
    // La sugerencia respeta el tope de lo ya cotizado de este tour.
    const booked = bookedTours.find((t) => t.id === id)?.totalQuantity ?? 0;
    const current = Number(form.getValues("quantity")) || paxCount;
    form.setValue(
      "quantity",
      Math.max(1, Math.min(current, Math.max(1, paxCount - booked))),
    );
  };

  const selectedTourLabel =
    bookedTours.find((t) => t.id === tourId)?.name ??
    tourSearch.items.find((t) => t.id === tourId)?.label;

  return (
    <Dialog open={open} onOpenChange={(next) => (next ? null : close())}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>Agregar línea</DialogTitle>
          <DialogDescription>
            Elige el tour y arma su combinación. La cantidad es el número de
            pasajeros.
          </DialogDescription>
        </DialogHeader>

        <form
          onSubmit={form.handleSubmit(async (values) => {
            setSubmitError(null);
            try {
              await addItemAsync(
                toAddBookingItemBody(
                  { ...values, tourAttributeValueIds: combinationIds },
                  tourId,
                ),
              );
              close();
            } catch (error) {
              setSubmitError(quoteErrorMessage(error));
            }
          })}
          className="space-y-4 py-2"
        >
          <Field>
            <FieldLabel>Tour</FieldLabel>
            <AsyncSearchPicker
              value={tourId || null}
              onValueChange={(id) => selectTour(id ?? "")}
              items={tourSearch.items}
              onSearchChange={tourSearch.onSearchChange}
              onLoadMore={() => void tourSearch.fetchNextPage()}
              hasNextPage={tourSearch.hasNextPage}
              isLoading={tourSearch.isLoading}
              isFetchingNextPage={tourSearch.isFetchingNextPage}
              selectedLabel={selectedTourLabel}
              placeholder="Buscar tour…"
              allowClear={false}
            />
          </Field>

          {!hasTour ? null : (
            <>
              <CombinationPicker
                lines={lineRows}
                selection={selection}
                onChange={setSelection}
              />

              {optional.length > 0 ? (
                <div className="space-y-2 rounded-lg border border-dashed px-3 py-3">
                  <p className="text-xs text-muted-foreground">
                    Opciones que no cambian el precio pero operaciones necesita.
                  </p>
                  <div className="grid gap-3 sm:grid-cols-2">
                    {optional.map((line) => {
                      const values = line.values.filter((v) => v.isActive);
                      const current =
                        values.find((v) => optionalValueIds.includes(v.id))
                          ?.id ?? "";
                      return (
                        <Field key={line.id}>
                          <FieldLabel>
                            {line.attributeName ?? line.attributeCode}
                          </FieldLabel>
                          <Select
                            items={values.map((v) => ({
                              value: v.id,
                              label: v.valueName ?? v.valueCode,
                            }))}
                            value={current}
                            disabled={values.length === 0}
                            onValueChange={(value) => {
                              if (typeof value !== "string") return;
                              // Uno por eje: se quita el anterior de esta línea.
                              const others = optionalValueIds.filter(
                                (id) => !values.some((v) => v.id === id),
                              );
                              form.setValue(
                                "optionalValueIds",
                                value ? [...others, value] : others,
                              );
                            }}
                          >
                            <SelectTrigger>
                              <SelectValue placeholder="Sin elegir" />
                            </SelectTrigger>
                            <SelectContent>
                              {values.map((value) => (
                                <SelectItem key={value.id} value={value.id}>
                                  {value.valueName ?? value.valueCode}
                                </SelectItem>
                              ))}
                            </SelectContent>
                          </Select>
                        </Field>
                      );
                    })}
                  </div>
                </div>
              ) : null}
            </>
          )}

          <Controller
            name="quantity"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid} className="w-40">
                <FieldLabel>Pasajeros</FieldLabel>
                <Input
                  type="number"
                  min={1}
                  max={Math.max(1, maxAllowed)}
                  {...field}
                  aria-invalid={fieldState.invalid}
                />
                <FieldDescription>
                  Máximo {maxAllowed} ({paxCount} pasajeros
                  {bookedQty > 0
                    ? ` menos ${bookedQty} ya cotizados de este tour`
                    : ""}
                  ).
                </FieldDescription>
                {!withinTourCap && hasTour ? (
                  <p className="text-[11px] text-amber-700 dark:text-amber-400">
                    Excede el tope del tour: baja la cantidad para agregar.
                  </p>
                ) : null}
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />

          {quoteError ? (
            <div
              role="alert"
              className="rounded-lg border border-destructive/40 bg-destructive/10 px-3 py-2 text-xs text-destructive"
            >
              {quoteErrorMessage(quoteError)}
            </div>
          ) : null}

          {quote ? (
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-dashed bg-muted/30 px-3 py-2 text-xs text-muted-foreground">
              <div className="flex flex-wrap items-center gap-2">
                <span>
                  {Number(quote.pricePerPax).toFixed(2)} {quote.currency} ×{" "}
                  {Number(quote.paxCount)} pax ={" "}
                  <strong>
                    {Number(quote.total).toFixed(2)} {quote.currency}
                  </strong>
                </span>
                <Badge variant={quote.fromTier ? "default" : "secondary"}>
                  {quote.fromTier ? "Tramo por volumen" : "Base + recargos"}
                </Badge>
                {Number(quote.groupProratePerPax ?? 0) > 0 ? (
                  <span className="text-[11px] text-muted-foreground">
                    (incluye +{Number(quote.groupProratePerPax).toFixed(2)}{" "}
                    {quote.currency}/pax de costos por grupo ÷ {bookedQty + pax}{" "}
                    pax)
                  </span>
                ) : null}
                <span>Se recalcula exacto en {mainCurrency} al guardar.</span>
              </div>
              {quote.currency.toUpperCase() !== mainCurrency.toUpperCase() ? (
                <Button
                  type="button"
                  size="xs"
                  variant="outline"
                  className="h-6 text-[11px]"
                  onClick={() =>
                    setSyncPairs([
                      {
                        from: quote.currency.toUpperCase(),
                        to: mainCurrency.toUpperCase(),
                      },
                    ])
                  }
                >
                  <RefreshCwIcon className="size-3" />
                  Sincronizar {quote.currency} → {mainCurrency}
                </Button>
              ) : null}
            </div>
          ) : null}

          {submitError ? (
            <div
              role="alert"
              className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-destructive/40 bg-destructive/10 px-3 py-2 text-xs text-destructive"
            >
              <span>{submitError}</span>
              {quote &&
              quote.currency.toUpperCase() !== mainCurrency.toUpperCase() ? (
                <Button
                  type="button"
                  size="xs"
                  variant="outline"
                  onClick={() =>
                    setSyncPairs([
                      {
                        from: quote.currency.toUpperCase(),
                        to: mainCurrency.toUpperCase(),
                      },
                    ])
                  }
                >
                  <RefreshCwIcon className="size-3" />
                  Sincronizar tasa
                </Button>
              ) : null}
            </div>
          ) : null}

          <DialogFooter className="pt-2">
            <Button
              type="button"
              variant="outline"
              onClick={close}
              disabled={isPending}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={isPending || !canSubmit}>
              {isPending ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              Agregar línea
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>

      <BookingRateSyncAllDialog
        bookingId={bookingId}
        pairs={syncPairs}
        onOpenChange={(next) => {
          if (!next) setSyncPairs(null);
        }}
        onSynced={() => {
          setSubmitError(null);
        }}
      />
    </Dialog>
  );
}
