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

import { useDeleteCustomer } from "../_hooks/use-delete-customer";
import type { CustomerResponse } from "../_types/customer";

type DeleteCustomerDialogProps = {
  customer: CustomerResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

export function DeleteCustomerDialog({
  customer,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteCustomerDialogProps) {
  const confirmId = useId();
  const { deleteCustomer, isPending } = useDeleteCustomer({
    redirectToList,
  });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const canDelete =
    Boolean(customer) && confirmation.trim() === (customer?.displayName ?? "");

  function handleConfirm() {
    if (!customer || !canDelete) return;
    deleteCustomer(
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
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar cliente</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente el
            cliente{" "}
            <span className="font-medium text-foreground">
              {customer?.displayName ?? ""}
            </span>
            .
          </AlertDialogDescription>
        </AlertDialogHeader>
        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe <span className="font-medium">{customer?.displayName}</span>{" "}
            para confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={customer?.displayName}
            disabled={isPending || !customer}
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
