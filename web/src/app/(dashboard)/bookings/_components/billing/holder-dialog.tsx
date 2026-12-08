"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useId } from "react";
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
  type HolderFormValues,
  holderSchema,
} from "../../_schemas/payment-schema";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  currency: string;
  /** Lo que queda sin asignar en la reserva; se muestra como referencia. */
  unassigned: number;
  title: string;
  submitLabel: string;
  isPending: boolean;
  defaultValues?: HolderFormValues;
  onSubmit: (values: HolderFormValues) => Promise<void>;
};

export function HolderDialog({
  open,
  onOpenChange,
  currency,
  unassigned,
  title,
  submitLabel,
  isPending,
  defaultValues,
  onSubmit,
}: Props) {
  const nameId = useId();
  const amountId = useId();

  const form = useForm<HolderFormValues>({
    resolver: zodResolver(holderSchema),
    defaultValues: defaultValues ?? {
      fullName: "",
      // Propone lo que falta por repartir, que es el caso normal.
      assignedAmount: unassigned > 0 ? unassigned : 0,
    },
  });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>
            El monto asignado es lo que la agencia le va a cobrar a esta
            persona, en {currency}.
          </DialogDescription>
        </DialogHeader>

        <form
          onSubmit={form.handleSubmit(async (values) => {
            await onSubmit(values);
            onOpenChange(false);
          })}
          className="space-y-4 py-2"
        >
          <Controller
            name="fullName"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor={nameId}>Nombre del titular</FieldLabel>
                <Input
                  id={nameId}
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
            name="assignedAmount"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor={amountId}>
                  Monto asignado ({currency})
                </FieldLabel>
                <Input
                  id={amountId}
                  type="number"
                  step="0.01"
                  min={0}
                  {...field}
                  aria-invalid={fieldState.invalid}
                />
                <p className="text-xs text-muted-foreground">
                  {unassigned > 0
                    ? `Quedan ${unassigned.toFixed(2)} ${currency} sin asignar.`
                    : "La reserva ya está repartida por completo."}
                </p>
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />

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
