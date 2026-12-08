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
import type { components } from "@/lib/api-types";

import { useActivateExchangeRate } from "../_hooks/use-toggle-exchange-rate";

type ActivateExchangeRateDialogProps = {
  item: components["schemas"]["ExchangeRateResponse"] | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateExchangeRateDialog({
  item,
  open,
  onOpenChange,
}: ActivateExchangeRateDialogProps) {
  const { activateExchangeRate, isPending } = useActivateExchangeRate(() => {
    onOpenChange(false);
  });

  function handleConfirm() {
    if (!item) return;
    activateExchangeRate({
      params: {
        path: {
          exchangeRateId: item.id,
        },
      },
    });
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar tipo de cambio</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la cotización de{" "}
            <span className="font-semibold text-foreground">
              {item?.baseCurrency}/{item?.targetCurrency}
            </span>{" "}
            del{" "}
            <span className="font-semibold text-foreground">
              {item?.rateDate}
            </span>
            ? Volverá a estar disponible para el sistema.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !item}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="size-4 animate-spin" /> : null}
            Reactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
