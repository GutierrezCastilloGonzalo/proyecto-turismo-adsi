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

import { useDeactivateExchangeRate } from "../_hooks/use-toggle-exchange-rate";

type DeactivateExchangeRateDialogProps = {
  item: components["schemas"]["ExchangeRateResponse"] | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function DeactivateExchangeRateDialog({
  item,
  open,
  onOpenChange,
}: DeactivateExchangeRateDialogProps) {
  const { deactivateExchangeRate, isPending } = useDeactivateExchangeRate(
    () => {
      onOpenChange(false);
    },
  );

  function handleConfirm() {
    if (!item) return;
    deactivateExchangeRate({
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
          <AlertDialogTitle>Desactivar tipo de cambio</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Estás seguro de desactivar la cotización de{" "}
            <span className="font-semibold text-foreground">
              {item?.baseCurrency}/{item?.targetCurrency}
            </span>{" "}
            del{" "}
            <span className="font-semibold text-foreground">
              {item?.rateDate}
            </span>
            ? No se utilizará para nuevas cotizaciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !item}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="size-4 animate-spin" /> : null}
            Desactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
