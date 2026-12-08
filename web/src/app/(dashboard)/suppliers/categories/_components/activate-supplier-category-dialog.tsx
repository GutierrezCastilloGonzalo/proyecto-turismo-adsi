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

import { useActivateSupplierCategory } from "../_hooks/use-activate-supplier-category";
import type { SupplierCategoryResponse } from "../_types/supplier-category";

type ActivateSupplierCategoryDialogProps = {
  supplierCategory: SupplierCategoryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateSupplierCategoryDialog({
  supplierCategory,
  open,
  onOpenChange,
}: ActivateSupplierCategoryDialogProps) {
  const { activateSupplierCategory, isPending } = useActivateSupplierCategory();

  function handleConfirm() {
    if (!supplierCategory) return;
    activateSupplierCategory(
      {
        params: {
          path: { supplierCategoryId: supplierCategory.id },
        },
      },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar categoría</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la categoría{" "}
            <span className="font-medium text-foreground">
              {supplierCategory?.name ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !supplierCategory}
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
