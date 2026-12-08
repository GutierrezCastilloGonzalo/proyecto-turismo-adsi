"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useEffect, useId } from "react";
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
import { Textarea } from "@/components/ui/textarea";

import type { PurchaseOrderResponse } from "../_hooks/use-purchase-order";
import {
  NOTES_MAX_LENGTH,
  type PurchaseOrderDetailsFormValues,
  purchaseOrderDetailsSchema,
  toPurchaseOrderDetailsForm,
} from "../_schemas/purchase-order-schema";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  order: PurchaseOrderResponse;
  isPending: boolean;
  /** Si rechaza, el diálogo queda abierto (el hook ya mostró el error). */
  onSubmit: (values: PurchaseOrderDetailsFormValues) => Promise<unknown>;
};

/** Notas para el proveedor y vencimiento del pago: se editan mientras la orden siga viva. */
export function PurchaseOrderDetailsDialog({
  open,
  onOpenChange,
  order,
  isPending,
  onSubmit,
}: Props) {
  const notesId = useId();
  const dueDateId = useId();

  const form = useForm<PurchaseOrderDetailsFormValues>({
    resolver: zodResolver(purchaseOrderDetailsSchema),
    defaultValues: toPurchaseOrderDetailsForm(order),
  });

  const { reset } = form;
  useEffect(() => {
    if (open) reset(toPurchaseOrderDetailsForm(order));
    // `order` cambia de identidad en cada refetch; se reinicia sólo al abrir.
  }, [open, reset]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Datos de la orden</DialogTitle>
          <DialogDescription>
            Las notas viajan con la orden al proveedor. El vencimiento ordena
            las cuentas por pagar.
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
          <Controller
            name="paymentDueDate"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor={dueDateId}>
                  Vencimiento del pago
                </FieldLabel>
                <DatePickerField
                  id={dueDateId}
                  value={field.value}
                  onChange={field.onChange}
                  placeholder="Sin vencimiento"
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />

          <Controller
            name="notes"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor={notesId}>
                  Notas para el proveedor
                </FieldLabel>
                <Textarea
                  id={notesId}
                  rows={4}
                  maxLength={NOTES_MAX_LENGTH}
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
              Guardar
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
