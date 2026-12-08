"use client";

import { Loader2Icon } from "lucide-react";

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

import { useActivateCurrency } from "../_hooks/use-activate-currency";
import type { CurrencyResponse } from "../_types/currency";

type ActivateCurrencyDialogProps = {
  currency: CurrencyResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateCurrencyDialog({
  currency,
  open,
  onOpenChange,
}: ActivateCurrencyDialogProps) {
  const { activateCurrency, isPending } = useActivateCurrency();

  function handleConfirm() {
    if (!currency) return;
    activateCurrency(
      { params: { path: { currencyId: currency.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar moneda</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la moneda{" "}
            <span className="font-medium text-foreground">
              {currency?.code ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !currency}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Reactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
