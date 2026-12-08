"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";

import { Button } from "@/components/ui/button";
import { DatePickerField } from "@/components/ui/date-picker-field";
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
  formatAmount,
  SUPPLIER_PAYMENT_METHODS,
} from "../_constants/purchase-order-display";
import type { PurchaseOrderResponse } from "../_hooks/use-purchase-order";
import {
  buildSupplierPaymentSchema,
  emptySupplierPayment,
  REFERENCE_MAX_LENGTH,
  type SupplierPaymentFormValues,
} from "../_schemas/supplier-payment-schema";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  order: PurchaseOrderResponse;
  isPending: boolean;
  /** Si rechaza, el diálogo queda abierto (el hook ya mostró el error). */
  onSubmit: (values: SupplierPaymentFormValues) => Promise<unknown>;
};

/**
 * Pago al proveedor en la moneda de la orden (sin tipo de cambio). El monto no
 * puede superar el saldo; el voucher se adjunta después, desde la fila del pago.
 */
export function RegisterSupplierPaymentDialog({
  open,
  onOpenChange,
  order,
  isPending,
  onSubmit,
}: Props) {
  const amountId = useId();
  const dateId = useId();
  const referenceId = useId();

  const schema = useMemo(
    () => buildSupplierPaymentSchema(order.balance),
    [order.balance],
  );
  const form = useForm<SupplierPaymentFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptySupplierPayment(),
  });

  const { reset } = form;
  useEffect(() => {
    if (open) reset(emptySupplierPayment());
  }, [open, reset]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Registrar pago</DialogTitle>
          <DialogDescription>
            {order.code} · {order.supplierName ?? "Proveedor"} · saldo{" "}
            {formatAmount(order.balance, order.currencyCode)}
          </DialogDescription>
        </DialogHeader>

        <form
          noValidate
          onSubmit={form.handleSubmit(async (values) => {
            try {
              await onSubmit(values);
              onOpenChange(false);
            } catch {
              // El hook ya avisó con un toast; el diálogo queda abierto.
            }
          })}
          className="space-y-4"
        >
          <div className="grid gap-3 sm:grid-cols-2">
            <Controller
              name="amount"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={amountId}>
                    Monto{order.currencyCode ? ` (${order.currencyCode})` : ""}
                  </FieldLabel>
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
              name="paymentDate"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={dateId}>Fecha de pago</FieldLabel>
                  <DatePickerField
                    id={dateId}
                    value={field.value}
                    onChange={field.onChange}
                    clearable={false}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <Controller
              name="method"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Método</FieldLabel>
                  <Select
                    items={SUPPLIER_PAYMENT_METHODS}
                    value={field.value}
                    onValueChange={(value) => {
                      if (typeof value === "string") field.onChange(value);
                    }}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {SUPPLIER_PAYMENT_METHODS.map((option) => (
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
              name="reference"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={referenceId}>Referencia</FieldLabel>
                  <Input
                    id={referenceId}
                    placeholder="Nº de operación"
                    maxLength={REFERENCE_MAX_LENGTH}
                    value={field.value}
                    onChange={field.onChange}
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

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isPending}
            >
              Cancelar
            </Button>
            <Button
              type="submit"
              disabled={isPending || form.formState.isSubmitting}
            >
              {isPending ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              Registrar pago
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
