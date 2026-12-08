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

import { useDeactivateSupplierCategory } from "../_hooks/use-deactivate-supplier-category";
import type { SupplierCategoryResponse } from "../_types/supplier-category";

type ArchiveSupplierCategoryDialogProps = {
  supplierCategory: SupplierCategoryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveSupplierCategoryDialog({
  supplierCategory,
  open,
  onOpenChange,
}: ArchiveSupplierCategoryDialogProps) {
  const { deactivateSupplierCategory, isPending } =
    useDeactivateSupplierCategory();

  function handleConfirm() {
    if (!supplierCategory) return;
    deactivateSupplierCategory(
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
          <AlertDialogTitle>Archivar categoría</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar la categoría{" "}
            <span className="font-medium text-foreground">
              {supplierCategory?.name ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !supplierCategory}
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
