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

import { useActivateCustomer } from "../_hooks/use-activate-customer";
import type { CustomerResponse } from "../_types/customer";

type ActivateCustomerDialogProps = {
  customer: CustomerResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateCustomerDialog({
  customer,
  open,
  onOpenChange,
}: ActivateCustomerDialogProps) {
  const { activateCustomer, isPending } = useActivateCustomer();

  function handleConfirm() {
    if (!customer) return;
    activateCustomer(
      {
        params: {
          path: { customerId: customer.id },
        },
      },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar cliente</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el cliente{" "}
            <span className="font-medium text-foreground">
              {customer?.displayName ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !customer}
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
