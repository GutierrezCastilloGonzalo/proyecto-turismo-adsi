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

import { useDeleteExchangeRate } from "../_hooks/use-delete-exchange-rate";

type DeleteExchangeRateDialogProps = {
  item: components["schemas"]["ExchangeRateResponse"] | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

export function DeleteExchangeRateDialog({
  item,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteExchangeRateDialogProps) {
  const { deleteExchangeRate, isPending } = useDeleteExchangeRate({
    redirectToList,
  });

  function handleConfirm() {
    if (!item) return;
    deleteExchangeRate(
      {
        params: {
          path: {
            exchangeRateId: item.id,
          },
        },
      },
      {
        onSuccess: () => onOpenChange(false),
        // El diálogo también se cierra con error: el toast (encima de todo
        // gracias al portal) muestra el motivo y no deja al usuario atascado.
        onError: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar tipo de cambio</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Estás seguro de eliminar definitivamente el registro de{" "}
            <span className="font-semibold text-foreground">
              {item?.baseCurrency}/{item?.targetCurrency}
            </span>{" "}
            del{" "}
            <span className="font-semibold text-foreground">
              {item?.rateDate}
            </span>
            ? Esta acción no se puede deshacer. Si solo quieres ocultarlo del
            listado, usa Desactivar en su lugar.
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
            Eliminar definitivamente
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
