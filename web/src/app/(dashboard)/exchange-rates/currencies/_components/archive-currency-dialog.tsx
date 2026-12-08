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

import { useDeactivateCurrency } from "../_hooks/use-deactivate-currency";
import type { CurrencyResponse } from "../_types/currency";

type ArchiveCurrencyDialogProps = {
  currency: CurrencyResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveCurrencyDialog({
  currency,
  open,
  onOpenChange,
}: ArchiveCurrencyDialogProps) {
  const { deactivateCurrency, isPending } = useDeactivateCurrency();

  function handleConfirm() {
    if (!currency) return;
    deactivateCurrency(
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
          <AlertDialogTitle>Archivar moneda</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar la moneda{" "}
            <span className="font-medium text-foreground">
              {currency?.code ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !currency}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Archivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
