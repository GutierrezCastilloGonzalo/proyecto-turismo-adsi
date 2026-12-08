"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useDeleteCurrency } from "../_hooks/use-delete-currency";
import type { CurrencyResponse } from "../_types/currency";

type DeleteCurrencyDialogProps = {
  currency: CurrencyResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

export function DeleteCurrencyDialog({
  currency,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteCurrencyDialogProps) {
  const confirmId = useId();
  const { deleteCurrency, isPending } = useDeleteCurrency({ redirectToList });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const canDelete =
    Boolean(currency) && confirmation.trim() === (currency?.code ?? "");

  function handleConfirm() {
    if (!currency || !canDelete) return;
    deleteCurrency(
      { params: { path: { currencyId: currency.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar moneda</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente la
            moneda{" "}
            <span className="font-medium text-foreground">
              {currency?.code ?? ""}
            </span>
            .
          </AlertDialogDescription>
        </AlertDialogHeader>

        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe <span className="font-medium">{currency?.code}</span> para
            confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={currency?.code}
            disabled={isPending || !currency}
            autoComplete="off"
          />
        </Field>

        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !canDelete}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Eliminar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
