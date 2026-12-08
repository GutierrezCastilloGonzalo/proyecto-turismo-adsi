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

import { useDeactivateCustomer } from "../_hooks/use-deactivate-customer";
import type { CustomerResponse } from "../_types/customer";

type ArchiveCustomerDialogProps = {
  customer: CustomerResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveCustomerDialog({
  customer,
  open,
  onOpenChange,
}: ArchiveCustomerDialogProps) {
  const { deactivateCustomer, isPending } = useDeactivateCustomer();

  function handleConfirm() {
    if (!customer) return;
    deactivateCustomer(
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
          <AlertDialogTitle>Archivar cliente</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el cliente{" "}
            <span className="font-medium text-foreground">
              {customer?.displayName ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !customer}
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
