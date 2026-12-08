"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useEffect, useId } from "react";
import { Controller, useForm } from "react-hook-form";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

import {
  emptyPayment,
  METHODS_REQUIRING_RECEIPT,
  PAYMENT_METHODS,
  type PaymentFormValues,
  paymentSchema,
  toConverted,
} from "../../_schemas/payment-schema";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Moneda de la reserva: contra ella se compara y se convierte todo. */
  bookingCurrency: string;
  title: string;
  description: string;
  submitLabel: string;
  isPending: boolean;
  /** Devolución: la moneda la hereda del abono original y no se puede cambiar. */
  lockedCurrency?: string;
  defaultValues?: PaymentFormValues;
  onSubmit: (values: PaymentFormValues) => Promise<void>;
};

export function PaymentDialog({
  open,
  onOpenChange,
  bookingCurrency,
  title,
  description,
  submitLabel,
  isPending,
  lockedCurrency,
  defaultValues,
  onSubmit,
}: Props) {
  const amountId = useId();
  const rateId = useId();
  const dateId = useId();
  const referenceId = useId();

  const form = useForm<PaymentFormValues>({
    resolver: zodResolver(paymentSchema),
    defaultValues:
      defaultValues ?? emptyPayment(lockedCurrency ?? bookingCurrency),
  });

  const { reset, setValue } = form;
  const amount = form.watch("amount");
  const currency = form.watch("currency");
  const exchangeRate = form.watch("exchangeRate");
  const method = form.watch("method");

  const isSameCurrency =
    currency?.toUpperCase() === bookingCurrency.toUpperCase();

  // En la moneda de la reserva la tasa sólo puede ser 1: el backend rechaza cualquier otra, así
  // que se fija sola en vez de dejar que el asesor escriba algo que va a fallar.
  useEffect(() => {
    if (isSameCurrency && exchangeRate !== 1) setValue("exchangeRate", 1);
  }, [isSameCurrency, exchangeRate, setValue]);

  useEffect(() => {
    if (open)
      reset(defaultValues ?? emptyPayment(lockedCurrency ?? bookingCurrency));
    // `defaultValues` se recrea en cada render del padre; se reinicia sólo al abrir.
  }, [open, reset, bookingCurrency, lockedCurrency]);

  const converted = toConverted(Number(amount), Number(exchangeRate));
  const needsReceipt = METHODS_REQUIRING_RECEIPT.includes(method);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>

        <form
          onSubmit={form.handleSubmit(async (values) => {
            await onSubmit(values);
            onOpenChange(false);
          })}
          className="space-y-4 py-2"
        >
          <div className="grid gap-3 sm:grid-cols-2">
            <Controller
              name="amount"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={amountId}>Monto recibido</FieldLabel>
                  <Input
                    id={amountId}
                    type="number"
                    step="0.01"
                    min={0}
                    {...field}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="currency"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Moneda</FieldLabel>
                  <Input
                    maxLength={3}
                    disabled={Boolean(lockedCurrency)}
                    {...field}
                    onChange={(e) =>
                      field.onChange(e.target.value.toUpperCase())
                    }
                    aria-invalid={fieldState.invalid}
                  />
                  {lockedCurrency ? (
                    <p className="text-xs text-muted-foreground">
                      Una devolución mantiene la moneda del abono original.
                    </p>
                  ) : null}
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </div>

          {!isSameCurrency ? (
            <Controller
              name="exchangeRate"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={rateId}>
                    Tipo de cambio ({currency} por {bookingCurrency})
                  </FieldLabel>
                  <Input
                    id={rateId}
                    type="number"
                    step="0.0001"
                    min={0}
                    {...field}
                    aria-invalid={fieldState.invalid}
                  />
                  <p className="text-xs text-muted-foreground">
                    El del voucher del banco. Se congela con el movimiento para
                    poder auditarlo después.
                  </p>
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          ) : null}

          <div className="grid gap-3 sm:grid-cols-2">
            <Controller
              name="method"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Forma de pago</FieldLabel>
                  <Select
                    items={PAYMENT_METHODS}
                    value={field.value}
                    onValueChange={(value) => {
                      if (typeof value === "string") field.onChange(value);
                    }}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {PAYMENT_METHODS.map((option) => (
                        <SelectItem key={option.value} value={option.value}>
                          {option.label}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="paymentDate"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={dateId}>Fecha</FieldLabel>
                  <Input
                    id={dateId}
                    type="datetime-local"
                    {...field}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </div>

          <Controller
            name="reference"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor={referenceId}>Referencia</FieldLabel>
                <Input
                  id={referenceId}
                  placeholder="Nº de operación bancaria"
                  value={field.value ?? ""}
                  onChange={field.onChange}
                  aria-invalid={fieldState.invalid}
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />

          {/* La conversión en vivo: sin esto nadie sabe cuánto va a descontar de la deuda. */}
          {!isSameCurrency && converted !== null ? (
            <div className="rounded-lg border border-dashed bg-muted/30 px-3 py-2 text-sm">
              {Number(amount).toFixed(2)} {currency} ÷ {Number(exchangeRate)} ={" "}
              <strong>
                {converted.toFixed(2)} {bookingCurrency}
              </strong>
              <span className="block text-xs text-muted-foreground">
                Ese es el monto que mueve el saldo de la reserva.
              </span>
            </div>
          ) : null}

          {needsReceipt ? (
            <p className="text-xs text-muted-foreground">
              Tarjeta y transferencia necesitan comprobante para poder
              aprobarse. Se sube después de registrar el movimiento.
            </p>
          ) : null}

          <DialogFooter className="pt-2">
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isPending}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={isPending}>
              {isPending ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              {submitLabel}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
