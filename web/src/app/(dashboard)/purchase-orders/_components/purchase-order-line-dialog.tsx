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

import { formatAmount } from "../_constants/purchase-order-display";
import type { PurchaseOrderLineResponse } from "../_hooks/use-purchase-order";
import {
  type PurchaseOrderLineFormValues,
  purchaseOrderLineSchema,
  toPurchaseOrderLineForm,
} from "../_schemas/purchase-order-line-schema";

type Props = {
  /** La línea a editar; `null` = cerrado. */
  line: PurchaseOrderLineResponse | null;
  currency: string | null;
  onOpenChange: (open: boolean) => void;
  isPending: boolean;
  /** Si rechaza, el diálogo queda abierto (el hook ya mostró el error). */
  onSubmit: (values: PurchaseOrderLineFormValues) => Promise<unknown>;
};

/** Cantidad y precio pactados con el proveedor; pueden diferir del costo estimado de la venta. */
export function PurchaseOrderLineDialog({
  line,
  currency,
  onOpenChange,
  isPending,
  onSubmit,
}: Props) {
  const quantityId = useId();
  const priceId = useId();

  const form = useForm<PurchaseOrderLineFormValues>({
    resolver: zodResolver(purchaseOrderLineSchema),
    defaultValues: { quantity: "", unitPrice: "" },
  });

  const { reset } = form;
  useEffect(() => {
    if (line) reset(toPurchaseOrderLineForm(line));
  }, [line, reset]);

  const quantity = Number(form.watch("quantity"));
  const unitPrice = Number(form.watch("unitPrice"));
  const preview =
    Number.isFinite(quantity) && Number.isFinite(unitPrice)
      ? formatAmount(Math.round(quantity * unitPrice * 100) / 100, currency)
      : "—";

  return (
    <Dialog open={line !== null} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Editar línea</DialogTitle>
          <DialogDescription>
            {line
              ? `Día ${line.dayNumber} · ${line.serviceName}`
              : "Línea de la orden"}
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
              name="quantity"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={quantityId}>Cantidad</FieldLabel>
                  <Input
                    id={quantityId}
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
              name="unitPrice"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={priceId}>
                    Precio unitario{currency ? ` (${currency})` : ""}
                  </FieldLabel>
                  <Input
                    id={priceId}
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
          </div>

          <p className="text-sm text-muted-foreground">
            Total de la línea:{" "}
            <strong className="text-foreground tabular-nums">{preview}</strong>
          </p>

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
