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

import { useDeactivateSupplier } from "../_hooks/use-deactivate-supplier";
import type { SupplierResponse } from "../_types/supplier";

type ArchiveSupplierDialogProps = {
  supplier: SupplierResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveSupplierDialog({
  supplier,
  open,
  onOpenChange,
}: ArchiveSupplierDialogProps) {
  const { deactivateSupplier, isPending } = useDeactivateSupplier();

  function handleConfirm() {
    if (!supplier) return;
    deactivateSupplier(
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
          <AlertDialogTitle>Archivar proveedor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el proveedor{" "}
            <span className="font-medium text-foreground">
              {supplier?.businessName ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !supplier}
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
