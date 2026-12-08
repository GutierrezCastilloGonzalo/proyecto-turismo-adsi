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

import { useActivateSupplier } from "../_hooks/use-activate-supplier";
import type { SupplierResponse } from "../_types/supplier";

type ActivateSupplierDialogProps = {
  supplier: SupplierResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateSupplierDialog({
  supplier,
  open,
  onOpenChange,
}: ActivateSupplierDialogProps) {
  const { activateSupplier, isPending } = useActivateSupplier();

  function handleConfirm() {
    if (!supplier) return;
    activateSupplier(
      {
        params: {
          path: { supplierId: supplier.id },
        },
      },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar proveedor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el proveedor{" "}
            <span className="font-medium text-foreground">
              {supplier?.businessName ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !supplier}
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
